using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text.Json;
using api.Data.Models;
using api.Dtos.Realtime;
using api.Extensions;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.Authentication;
using api.Infrastructure.Connections;
using api.Infrastructure.Meetings;
using api.Infrastructure.Realtime;
using api.Managers.Conversations;
using api.Managers.Conversations.Dtos;
using api.Managers.Conversations.Interfaces;
using api.Managers.ReadAloud.Interfaces;
using api.Tools;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Realtidskanalen (WebSocket) mellem web og api. Protokollen står i api/.claude/CLAUDE.md under Realtidsprotokol.
/// Hver beskedtype går til højst én manager: user_message, speech_end, cancel, interrupt, warmup, voice_start og confirmation_response
/// går til samtalemotoren (IConversationManager), møderne (meeting_*) til møde-manageren (RealtimeController.Meetings.cs), og oplæsningen af
/// dokumenter (read_aloud_*, step 56) til forbindelsens ReadAloudSession, som laver lyden med IReadAloudManager. Et svar, en ytring og en opvarmning kører i baggrunden i deres eget scope, så
/// beskedløkken kan modtage cancel og lyd imens. Lyd (PCM16 i 16 kHz) mellem speech_start og speech_end samles i hukommelsen og
/// gemmes aldrig (step 12). Skjult i OpenAPI, fordi Swagger UI ikke kan bruge WebSockets.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[ApiExplorerSettings(IgnoreApi = true)]
[Authorize(Policy = AuthorizationPolicies.UserContext)]
public partial class RealtimeController(
    IServiceScopeFactory scopeFactory,
    VoiceActivity voiceActivity,
    RealtimeConnections realtimeConnections,
    MeetingRecordings meetingRecordings,
    IHostApplicationLifetime lifetime,
    IHostEnvironment environment,
    IConfiguration configuration,
    ILogger<RealtimeController> logger) : ControllerBase
{
    public const int ProtocolVersion = 10;
    public const int MaxMessageBytes = 64 * 1024;

    /// <summary>Den længste ytring, der samles. Når den er nået, slutter ytringen, som om klienten havde sendt speech_end.</summary>
    public const int MaxUtteranceBytes = ConversationManager.MaxUtteranceMs / 1000 * PcmAudioHelper.SpeechInSampleRate * 2;

    /// <summary>Så længe venter en ny ytring på, at det svar, den afbrød, er gemt, så beskederne kommer i den rigtige rækkefølge.</summary>
    private static readonly TimeSpan PreviousAnswerWait = TimeSpan.FromSeconds(10);

    /// <summary>Så længe venter status og voice_status på, at systembeskeden er sendt til serveren (step 29 og 48). Er serveren langsommere, sendes status alligevel.</summary>
    private static readonly TimeSpan PrimeWait = TimeSpan.FromSeconds(20);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [HttpGet]
    public async Task Connect(CancellationToken cancellationToken)
    {
        if (!HttpContext.WebSockets.IsWebSocketRequest)
        {
            HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        var userId = UserContext.RequireUserId(User);
        var isAdmin = UserContext.IsAdmin(User);
        using var socket = await HttpContext.WebSockets.AcceptWebSocketAsync();
        using var channel = new RealtimeChannel(socket, MaxMessageBytes);
        await channel.SendJsonAsync(RealtimeMapper.ToHelloMessageDto(ProtocolVersion, userId), cancellationToken);

        // Baggrundsjob kan sende til brugerens åbne forbindelser, fx forslagene under et møde (step 17).
        using var registration = realtimeConnections.Register(userId, channel);

        var warmUp = Task.CompletedTask;
        var voiceWarmUp = Task.CompletedTask;
        var confirmationTurns = new List<Task>();

        // Alle svar og ytringer i gang (step 27): Stop stopper alle, og en ny ytring stopper de ældre, når dens tekst er gyldig.
        using var turns = new AnswerTurns();

        // Det, assistenten har læst op, til ekko-filteret (step 27), og hvornår den seneste ytrings transskription er færdig. Ytringerne
        // transskriberes i rækkefølge, og en ny ytring annullerer ikke en transskription, der er i gang.
        var assistantSpeech = new AssistantSpeech();
        var lastTranscribed = Task.CompletedTask;

        // Bekræftelser, svaret venter på (tools.md regel 10). Nøglen er kaldets id.
        var confirmations = new ConcurrentDictionary<string, TaskCompletionSource<bool>>();

        // Mødet, forbindelsen optager (step 15). Mens det findes, hører lyden fra mikrofonen til mødet og ikke til en ytring.
        MeetingSession? meeting = null;

        // Oplæsningen af et dokument (step 56). Den hører til forbindelsen og stopper, når den lukkes, eller et møde begynder at optage.
        await using var readAloud = new ReadAloudSession(
            readAloudEvent => readAloudEvent.Kind == ReadAloudEventKind.Audio
                ? channel.SendAsync(readAloudEvent.Audio, WebSocketMessageType.Binary, cancellationToken)
                : channel.SendJsonAsync(readAloudEvent.ToRealtimeMessageDto(), cancellationToken),
            (text, token) => SynthesizeSentenceAsync(userId, text, token),
            assistantSpeech,
            configuration.GetValue("ReadAloud:SentencesAhead", ReadAloudSession.DefaultSentencesAhead),
            () => meeting is not null,
            logger,
            cancellationToken);

        // Ytringen, der optages lige nu (mellem speech_start og speech_end), og samtalen, den hører til.
        MemoryStream? utterance = null;
        Guid? utteranceConversationId = null;
        Guid? utteranceProjectId = null;
        var utterancePlayback = false;
        IDisposable? voiceSession = null;

        // Bevidst afvigelse (api/.claude/CLAUDE.md): en WebSocket kan ikke svare via GlobalExceptionHandler,
        // så løkken håndterer selv, at forbindelsen forsvinder, og at appen lukker.
        try
        {
            while (channel.State == WebSocketState.Open)
            {
                var (type, payload) = await channel.ReceiveAsync(cancellationToken);
                if (type == WebSocketMessageType.Close)
                {
                    await channel.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null);
                    break;
                }

                if (payload is null)
                {
                    await channel.CloseOutputAsync(WebSocketCloseStatus.MessageTooBig, $"Højst {MaxMessageBytes} bytes pr. besked.");
                    break;
                }

                if (type == WebSocketMessageType.Binary)
                {
                    if (meeting is not null)
                    {
                        // Under et møde hører al lyden til optagelsen. Under pause gemmes intet. Har en anden fane eller enhed taget
                        // optagelsen, får browseren besked, og lyden herfra kommer ikke med.
                        if (meeting.TakenOver)
                        {
                            await meeting.SendTakenOverAsync();
                            await meeting.DisposeAsync();
                            meeting = null;
                        }
                        else if (meeting.Recording)
                        {
                            meeting.Append(payload);
                        }

                        continue;
                    }

                    // Lyd fra mikrofonen hører til ytringen, der optages. Lyd uden for en ytring ignoreres.
                    if (utterance is not null)
                    {
                        utterance.Write(payload);
                        if (utterance.Length >= MaxUtteranceBytes)
                        {
                            EndUtterance(utteranceConversationId, utteranceProjectId);
                        }
                    }

                    continue;
                }

                var message = Parse(payload);
                switch (message?.Type)
                {
                    case RealtimeMessageTypes.Ping:
                        await channel.SendJsonAsync(RealtimeMapper.ToPongMessageDto(message.Id, DateTime.UtcNow), cancellationToken);
                        break;
                    case RealtimeMessageTypes.Echo:
                        await channel.SendJsonAsync(RealtimeMapper.ToEchoMessageDto(message.Text ?? string.Empty), cancellationToken);
                        break;
                    case RealtimeMessageTypes.UserMessage when turns.IsBusy:
                        await channel.SendJsonAsync(RealtimeMapper.ToBusyErrorMessageDto(), cancellationToken);
                        break;
                    case RealtimeMessageTypes.UserMessage:
                        var typed = turns.Begin(cancellationToken);
                        turns.Attach(typed, AnswerAsync(channel, userId, isAdmin, message.ConversationId, message.Text ?? string.Empty, message.AttachmentIds,
                            new VoiceOptionsDto { Speak = message.Speak == true }, message.ProjectId, confirmations, assistantSpeech, readAloud, typed.Token,
                            cancellationToken));
                        break;
                    case RealtimeMessageTypes.Cancel:
                    case RealtimeMessageTypes.Interrupt:
                        // Stop gælder svaret. En oplæsning af et dokument har sine egne knapper (read_aloud_control).
                        turns.CancelAll();
                        break;
                    case RealtimeMessageTypes.ReadAloudControl when message.ReadId is { } readId && ParseReadAloudAction(message.Action) is { } action:
                        await readAloud.ControlAsync(action, readId);
                        break;
                    case RealtimeMessageTypes.ReadAloudControl:
                        await channel.SendJsonAsync(RealtimeMapper.ToErrorMessageDto("read_aloud_control skal have readId og action (pause, resume, skip eller stop)."), cancellationToken);
                        break;
                    case RealtimeMessageTypes.ReadAloudPlayed when message.ReadId is { } playedId && message.Index is { } playedIndex:
                        await readAloud.PlayedAsync(playedId, playedIndex);
                        break;
                    case RealtimeMessageTypes.ReadAloudPlayed:
                        await channel.SendJsonAsync(RealtimeMapper.ToErrorMessageDto("read_aloud_played skal have readId og index."), cancellationToken);
                        break;
                    case RealtimeMessageTypes.ConfirmationResponse:
                        if (message.CallId is { } callId && confirmations.TryRemove(callId, out var pending))
                        {
                            pending.TrySetResult(message.Approved == true);
                        }

                        break;
                    case RealtimeMessageTypes.WarmUp when warmUp.IsCompleted:
                        warmUp = WarmUpAsync(channel, userId, isAdmin, cancellationToken);
                        break;
                    case RealtimeMessageTypes.WarmUp:
                        break;
                    case RealtimeMessageTypes.VoiceStart:
                        voiceSession ??= voiceActivity.Begin();
                        if (voiceWarmUp.IsCompleted)
                        {
                            voiceWarmUp = WarmUpVoiceAsync(channel, userId, isAdmin, speak: message.Speak != false, cancellationToken);
                        }

                        break;
                    case RealtimeMessageTypes.VoiceStop:
                        voiceSession?.Dispose();
                        voiceSession = null;
                        break;
                    case RealtimeMessageTypes.MeetingStart when message.MeetingId is { } meetingId:
                        if (meeting is not null && meeting.MeetingId != meetingId && !meeting.TakenOver)
                        {
                            await channel.SendJsonAsync(RealtimeMapper.ToErrorMessageDto("Forbindelsen optager allerede et andet møde. Stop det først."), cancellationToken);
                        }
                        else if (meeting is null || meeting.TakenOver)
                        {
                            // Tager browseren optagelsen tilbage fra en anden fane, startes en ny session på samme optagelse.
                            if (meeting is not null)
                            {
                                await meeting.DisposeAsync();
                            }

                            // Et møde optages ikke, mens et dokument læses op på samme forbindelse.
                            await readAloud.StopAsync();

                            meeting = new MeetingSession(this, channel, userId, isAdmin, meetingId, confirmations, cancellationToken);
                            if (!await meeting.StartAsync())
                            {
                                await meeting.DisposeAsync();
                                meeting = null;
                            }
                        }

                        break;
                    case RealtimeMessageTypes.MeetingStart:
                        await channel.SendJsonAsync(RealtimeMapper.ToErrorMessageDto("meeting_start skal have meetingId."), cancellationToken);
                        break;
                    case RealtimeMessageTypes.MeetingPause or RealtimeMessageTypes.MeetingResume or RealtimeMessageTypes.MeetingStop when meeting is null:
                        await channel.SendJsonAsync(RealtimeMapper.ToErrorMessageDto("Forbindelsen optager ikke et møde. Send meeting_start først."), cancellationToken);
                        break;
                    case RealtimeMessageTypes.MeetingPause or RealtimeMessageTypes.MeetingResume or RealtimeMessageTypes.MeetingStop when meeting.TakenOver:
                        // En anden fane eller enhed optager nu: pause og stop herfra må ikke ramme dens optagelse.
                        await meeting.SendTakenOverAsync();
                        await meeting.DisposeAsync();
                        meeting = null;
                        break;
                    case RealtimeMessageTypes.MeetingPause:
                        await meeting!.PauseAsync();
                        break;
                    case RealtimeMessageTypes.MeetingResume:
                        await meeting!.ResumeAsync();
                        break;
                    case RealtimeMessageTypes.MeetingStop:
                        await meeting!.StopAsync();
                        await meeting.DisposeAsync();
                        meeting = null;
                        break;
                    case RealtimeMessageTypes.SpeechStart or RealtimeMessageTypes.SpeechEnd or RealtimeMessageTypes.SpeechCancel when meeting is not null:
                        // I et møde bliver en ytring aldrig til en besked eller et ja til en bekræftelse.
                        break;
                    case RealtimeMessageTypes.SpeechStart:
                        utterance?.Dispose();
                        utterance = new MemoryStream();
                        utteranceConversationId = message.ConversationId;
                        utteranceProjectId = message.ProjectId;
                        utterancePlayback = message.Playback == true;
                        break;
                    case RealtimeMessageTypes.SpeechEnd:
                        if (utterance is not null)
                        {
                            EndUtterance(message.ConversationId ?? utteranceConversationId, message.ProjectId ?? utteranceProjectId);
                        }

                        break;
                    case RealtimeMessageTypes.SpeechCancel:
                        // Ytringen var baggrundslyd (browserens taleregistrering): lyden glemmes og skrives ikke ned.
                        utterance?.Dispose();
                        utterance = null;
                        break;
                    case null:
                        await channel.SendJsonAsync(RealtimeMapper.ToErrorMessageDto("Beskeden er ikke gyldig JSON med feltet type."), cancellationToken);
                        break;
                    default:
                        await channel.SendJsonAsync(RealtimeMapper.ToErrorMessageDto($"Ukendt beskedtype: {message.Type}."), cancellationToken);
                        break;
                }
            }
        }
        catch (WebSocketException) when (channel.State is WebSocketState.Aborted or WebSocketState.Closed or WebSocketState.CloseReceived)
        {
            // Klienten forsvandt uden at lukke pænt.
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Forbindelsen eller appen lukker.
        }
        finally
        {
            // Et svar i gang stoppes, og det, der nåede at komme, gemmes, før forbindelsen lukkes. Lyden, der ikke er sendt, forsvinder.
            // Et møde optager videre uden forbindelsen, til browseren tager det op igen (MeetingSession.DisposeAsync).
            if (meeting is not null)
            {
                await meeting.DisposeAsync();
            }

            utterance?.Dispose();
            voiceSession?.Dispose();
            turns.CancelAll();
            await Task.WhenAll([warmUp, voiceWarmUp, .. confirmationTurns, .. turns.Pending()]);
        }

        // Ytringen er slut og transskriberes i baggrunden. Venter en bekræftelse, er ytringen svaret på den. Ellers bliver den
        // en ny besked, hvis teksten er gyldig, og så stoppes et svar, der stadig kører, fordi brugeren afbrød det ved at tale (step 27:
        // først efter transskriptionen, så støj og ekko ikke stopper svaret).
        void EndUtterance(Guid? conversationId, Guid? projectId)
        {
            var pcm = utterance!.ToArray();
            var playback = utterancePlayback;
            utterance.Dispose();
            utterance = null;
            utterancePlayback = false;
            if (!confirmations.IsEmpty)
            {
                confirmationTurns.RemoveAll(x => x.IsCompleted);
                confirmationTurns.Add(ConfirmBySpeechAsync(channel, userId, isAdmin, pcm, confirmations, cancellationToken));
                return;
            }

            var previousTranscribed = lastTranscribed;
            var transcribed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            lastTranscribed = transcribed.Task;
            var turn = turns.Begin(cancellationToken);
            turns.Attach(turn, SpeechTurnAsync(channel, userId, isAdmin, pcm, playback, conversationId, projectId, turn, turns, previousTranscribed,
                transcribed, confirmations, assistantSpeech, readAloud, cancellationToken));
        }
    }

    /// <summary>
    /// Streamer svaret på en besked. Kaster aldrig: fejl sendes som error (afvigelsen i api/.claude/CLAUDE.md). Svaret og forbindelsens oplæsning
    /// (step 56) deler lyden: når svaret begynder at læse op, venter det på, at sætningen fra oplæsningen er sendt, og oplæsningen holder pause.
    /// Svaret tæller som et svar i chatten i VoiceActivity (step 88), så baggrundsjobbene venter.
    /// Værktøjet Læs dokument op når oplæsningen gennem RealtimeAnswerContext i svarets scope.
    /// </summary>
    private async Task AnswerAsync(RealtimeChannel channel, Guid userId, bool isAdmin, Guid? conversationId, string text, IReadOnlyList<Guid>? attachmentIds,
        VoiceOptionsDto voice, Guid? projectId, ConcurrentDictionary<string, TaskCompletionSource<bool>> confirmations, AssistantSpeech assistantSpeech,
        ReadAloudSession readAloud, CancellationToken answerToken, CancellationToken connectionToken)
    {
        // Baggrundsjobbene med en sprogmodel eller embeddings venter, mens brugeren venter på svaret (step 88).
        using var chatAnswer = voiceActivity.BeginChatAnswer();
        Guid? messageId = null;
        var answerKey = new object();
        var timeout = ToolSettings.From(configuration).ConfirmationTimeout;
        Task<bool> ConfirmAsync(ToolConfirmationDto request, CancellationToken token) =>
            ConfirmToolCallAsync(channel, confirmations, request, timeout, token, connectionToken);
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<RealtimeAnswerContext>().Set(readAloud, answerKey, voice.Speak);
            var conversationManager = scope.ServiceProvider.GetRequiredService<IConversationManager>();
            await foreach (var conversationEvent in conversationManager.SendMessageAsync(userId, conversationId, text, attachmentIds, ConfirmAsync, voice, projectId, answerToken))
            {
                messageId = conversationEvent.AssistantMessageId ?? messageId;
                if (conversationEvent.Kind == ConversationEventKind.AudioStart)
                {
                    await readAloud.BeginAnswerAudioAsync(answerKey, answerToken);
                }

                if (conversationEvent.Kind == ConversationEventKind.Audio)
                {
                    // Sætningen, der læses op, huskes til ekko-filteret (step 27).
                    if (conversationEvent.Text is { Length: > 0 } spoken)
                    {
                        assistantSpeech.Add(spoken);
                    }

                    // Oplæsningen som binære rammer med PCM16 mono i sampleraten fra audio_start.
                    await channel.SendAsync(conversationEvent.Audio, WebSocketMessageType.Binary, connectionToken);
                    continue;
                }

                await channel.SendJsonAsync(conversationEvent.ToRealtimeMessageDto(), connectionToken);
                if (conversationEvent.Kind == ConversationEventKind.AudioEnd)
                {
                    readAloud.EndAnswer(answerKey);
                }
            }
        }
        catch (OperationCanceledException) when (answerToken.IsCancellationRequested)
        {
            // Stoppet, før svaret begyndte. Er forbindelsen stadig åben, får klienten besked.
            await TrySendAsync(channel, RealtimeMapper.ToAssistantDoneMessageDto(messageId, ConversationMessageStatus.Cancelled), connectionToken);
        }
        catch (Exception ex) when (ex is WebSocketException || (ex is IOException && channel.State != WebSocketState.Open))
        {
            // Klienten forsvandt midt i svaret. Svaret er gemt af samtalemotoren.
        }
        catch (Exception ex)
        {
            await SendErrorAsync(channel, RealtimeMessageTypes.UserMessage, messageId, ex, isAdmin, connectionToken);
        }
        finally
        {
            // En oplæsning, svaret startede eller fortsatte, går i gang nu, og lyden er fri igen.
            readAloud.EndAnswer(answerKey);
        }
    }

    /// <summary>Lyden til én sætning i en oplæsning (step 56), i sit eget scope. null, når rollen Tale ud ikke kan bruges.</summary>
    private async Task<ReadAloudAudio?> SynthesizeSentenceAsync(Guid userId, string text, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var audio = await scope.ServiceProvider.GetRequiredService<IReadAloudManager>().SynthesizeAsync(userId, text, cancellationToken);
        return audio is null ? null : new ReadAloudAudio(audio.SampleRate, audio.Pcm16);
    }

    private static ReadAloudAction? ParseReadAloudAction(string? action) => action?.Trim().ToLowerInvariant() switch
    {
        "pause" => ReadAloudAction.Pause,
        "resume" => ReadAloudAction.Resume,
        "stop" => ReadAloudAction.Stop,
        "skip" => ReadAloudAction.Skip,
        _ => null
    };

    /// <summary>
    /// En ytring, der bliver til en ny besked: tale ind, transcript_final og så svaret, som læses op. Ytringerne transskriberes i
    /// rækkefølge (previousTranscribed), og en ny ytring annullerer ikke en transskription, der er i gang. De ældre svar stoppes først,
    /// når teksten er gyldig: en ytring, der er støj, ekko eller tekst på et andet sprog, rører dem ikke (step 27). Så gemmes de
    /// afbrudte svar, så den nye besked kommer efter dem i samtalen. Stop (annullering) og lukning af forbindelsen stopper også
    /// transskriptionen. Kaster aldrig.
    /// </summary>
    private async Task SpeechTurnAsync(RealtimeChannel channel, Guid userId, bool isAdmin, byte[] pcm, bool playback, Guid? conversationId, Guid? projectId,
        AnswerTurn turn, AnswerTurns turns, Task previousTranscribed, TaskCompletionSource transcribed,
        ConcurrentDictionary<string, TaskCompletionSource<bool>> confirmations, AssistantSpeech assistantSpeech, ReadAloudSession readAloud,
        CancellationToken connectionToken)
    {
        var answerToken = turn.Token;
        TranscriptionResultDto transcript;
        try
        {
            try
            {
                await previousTranscribed.WaitAsync(answerToken);
                await using var scope = scopeFactory.CreateAsyncScope();

                // Det, assistenten har sagt, sammenlignes kun, når den talte, da ytringen begyndte (klientens playback).
                transcript = await scope.ServiceProvider.GetRequiredService<IConversationManager>().TranscribeAsync(userId, pcm,
                    assistantSaid: playback ? assistantSpeech.Recent() : null, cancellationToken: answerToken);
            }
            finally
            {
                // Næste ytring må gerne begynde at transskribere, uanset hvordan denne endte.
                transcribed.TrySetResult();
            }

            if (transcript.Outcome is TranscriptionOutcome.NoModel or TranscriptionOutcome.ServerInactive)
            {
                await TrySendAsync(channel, RealtimeMapper.ToSpeechUnavailableErrorMessageDto(transcript.Outcome), connectionToken);
                return;
            }

            await channel.SendJsonAsync(transcript.ToTranscriptFinalMessageDto(), connectionToken);
            if (transcript.Outcome is TranscriptionOutcome.Empty or TranscriptionOutcome.Filtered)
            {
                return;
            }

            // Brugeren sagde noget: de svar, der kører, stoppes, og de gemmes først, så den nye besked kommer efter dem i samtalen.
            try
            {
                await Task.WhenAll(turns.CancelOlder(turn)).WaitAsync(PreviousAnswerWait, answerToken);
            }
            catch (TimeoutException)
            {
                logger.LogWarning("The previous answer was still running {Seconds} s after it was interrupted", PreviousAnswerWait.TotalSeconds);
            }
        }
        catch (OperationCanceledException) when (answerToken.IsCancellationRequested)
        {
            // Stop eller en ny ytring med en gyldig tekst kom, eller forbindelsen lukkede, før ytringen var transskriberet.
            return;
        }
        catch (Exception ex) when (ex is WebSocketException || (ex is IOException && channel.State != WebSocketState.Open))
        {
            return;
        }
        catch (Exception ex)
        {
            await SendErrorAsync(channel, RealtimeMessageTypes.SpeechEnd, null, ex, isAdmin, connectionToken);
            return;
        }

        await AnswerAsync(channel, userId, isAdmin, conversationId, transcript.Text, null, new VoiceOptionsDto { Speak = true, Spoken = true },
            projectId, confirmations, assistantSpeech, readAloud, answerToken, connectionToken);
    }

    /// <summary>
    /// En ytring, mens en bekræftelse venter: er den et ja eller et nej, afgør den bekræftelsen (tools.md regel 10). Ellers venter
    /// kortet på skærmen stadig. Ytringen bliver aldrig til en ny besked. Kaster aldrig.
    /// </summary>
    private async Task ConfirmBySpeechAsync(RealtimeChannel channel, Guid userId, bool isAdmin, byte[] pcm,
        ConcurrentDictionary<string, TaskCompletionSource<bool>> confirmations, CancellationToken connectionToken)
    {
        try
        {
            TranscriptionResultDto transcript;
            await using (var scope = scopeFactory.CreateAsyncScope())
            {
                transcript = await scope.ServiceProvider.GetRequiredService<IConversationManager>().TranscribeAsync(userId, pcm, answer: true,
                    cancellationToken: connectionToken);
            }

            if (transcript.Outcome is TranscriptionOutcome.NoModel or TranscriptionOutcome.ServerInactive)
            {
                await TrySendAsync(channel, RealtimeMapper.ToSpeechUnavailableErrorMessageDto(transcript.Outcome), connectionToken);
                return;
            }

            if (transcript.ConfirmationAnswer is { } approved)
            {
                foreach (var callId in confirmations.Keys)
                {
                    if (confirmations.TryRemove(callId, out var pending))
                    {
                        pending.TrySetResult(approved);
                    }
                }
            }

            await channel.SendJsonAsync(transcript.ToTranscriptFinalMessageDto(forConfirmation: true), connectionToken);
        }
        catch (OperationCanceledException) when (connectionToken.IsCancellationRequested)
        {
        }
        catch (Exception ex) when (ex is WebSocketException || (ex is IOException && channel.State != WebSocketState.Open))
        {
            // Klienten forsvandt.
        }
        catch (Exception ex)
        {
            await SendErrorAsync(channel, RealtimeMessageTypes.SpeechEnd, null, ex, isAdmin, connectionToken);
        }
    }

    /// <summary>
    /// Beder klienten om at godkende et kald og venter på confirmation_response (tools.md regel 10). Kommer svaret ikke inden
    /// Tools:ConfirmationTimeoutSeconds, er kaldet afvist. Stop (annullering af svaret) går videre.
    /// </summary>
    private static async Task<bool> ConfirmToolCallAsync(RealtimeChannel channel, ConcurrentDictionary<string, TaskCompletionSource<bool>> confirmations,
        ToolConfirmationDto request, TimeSpan timeout, CancellationToken answerToken, CancellationToken connectionToken)
    {
        var pending = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        confirmations[request.CallId] = pending;
        try
        {
            await channel.SendJsonAsync(request.ToConfirmationRequestMessageDto(timeout), connectionToken);
            using var expires = CancellationTokenSource.CreateLinkedTokenSource(answerToken);
            expires.CancelAfter(timeout);
            try
            {
                return await pending.Task.WaitAsync(expires.Token);
            }
            catch (OperationCanceledException) when (!answerToken.IsCancellationRequested)
            {
                return false;
            }
        }
        finally
        {
            confirmations.TryRemove(request.CallId, out _);
        }
    }

    /// <summary>
    /// Indlæser modellerne til rollen Samtale og (med Læring og hukommelse) Embeddings og sender systembeskeden til serveren (PrimeAsync) og svarer
    /// først bagefter med status (step 48), så Klar til samtale betyder, at første svar er hurtigt. Hvert trin meldes som warmup_step, mens det
    /// gøres. Kaster aldrig.
    /// </summary>
    private async Task WarmUpAsync(RealtimeChannel channel, Guid userId, bool isAdmin, CancellationToken connectionToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var conversationManager = scope.ServiceProvider.GetRequiredService<IConversationManager>();
            WarmUpReport report = step => channel.SendJsonAsync(step.ToWarmUpStepMessageDto(), connectionToken);
            var result = await conversationManager.WarmUpAsync(userId, report, connectionToken);
            var prime = result.Outcome is WarmUpOutcome.Ready or WarmUpOutcome.AlreadyLoaded or WarmUpOutcome.Skipped
                ? conversationManager.PrimeAsync(userId, spoken: false, report: report, cancellationToken: connectionToken)
                : Task.CompletedTask;
            await WaitForPrimeAsync(prime, connectionToken);
            await channel.SendJsonAsync(result.ToStatusMessageDto(), connectionToken);
            await prime;
        }
        catch (OperationCanceledException) when (connectionToken.IsCancellationRequested)
        {
        }
        catch (Exception ex) when (ex is WebSocketException || (ex is IOException && channel.State != WebSocketState.Open))
        {
            // Klienten forsvandt.
        }
        catch (Exception ex)
        {
            await SendErrorAsync(channel, RealtimeMessageTypes.WarmUp, null, ex, isAdmin, connectionToken);
        }
    }

    /// <summary>
    /// Den håndfri tilstand starter: indlæser modellerne til Tale ind og Samtale og, når svarene læses op (speak), Tale ud og svarer med
    /// voice_status. Hvert trin meldes som warmup_step (step 48). Kaster aldrig.
    /// </summary>
    private async Task WarmUpVoiceAsync(RealtimeChannel channel, Guid userId, bool isAdmin, bool speak, CancellationToken connectionToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var conversationManager = scope.ServiceProvider.GetRequiredService<IConversationManager>();
            WarmUpReport report = step => channel.SendJsonAsync(step.ToWarmUpStepMessageDto(), connectionToken);
            var result = await conversationManager.WarmUpVoiceAsync(speak, report, connectionToken);

            // voice_status siger, at klienten kan begynde at tale. Det må den først, når systembeskeden er sendt til serveren: en ytring, der
            // kommer under opvarmningen af prompten, venter ellers på den (målt i step 29: første lyd efter 13,5 s mod 1,5 s). Er serveren
            // langsom, sendes status alligevel efter PrimeWait, og opvarmningen kører videre.
            var prime = result.Chat.Outcome is WarmUpOutcome.Ready or WarmUpOutcome.AlreadyLoaded or WarmUpOutcome.Skipped
                ? conversationManager.PrimeAsync(userId, spoken: true, report: report, cancellationToken: connectionToken)
                : Task.CompletedTask;
            await WaitForPrimeAsync(prime, connectionToken);
            await channel.SendJsonAsync(result.ToVoiceStatusMessageDto(isAdmin), connectionToken);
            await prime;
        }
        catch (OperationCanceledException) when (connectionToken.IsCancellationRequested)
        {
        }
        catch (Exception ex) when (ex is WebSocketException || (ex is IOException && channel.State != WebSocketState.Open))
        {
            // Klienten forsvandt.
        }
        catch (Exception ex)
        {
            await SendErrorAsync(channel, RealtimeMessageTypes.VoiceStart, null, ex, isAdmin, connectionToken);
        }
    }

    /// <summary>Venter højst PrimeWait på, at systembeskeden er sendt til serveren. Er serveren langsom, kører opvarmningen videre, og status sendes alligevel.</summary>
    private static async Task WaitForPrimeAsync(Task prime, CancellationToken connectionToken)
    {
        using var wait = CancellationTokenSource.CreateLinkedTokenSource(connectionToken);
        wait.CancelAfter(PrimeWait);
        try
        {
            await prime.WaitAsync(wait.Token);
        }
        catch (OperationCanceledException) when (!connectionToken.IsCancellationRequested)
        {
            // For langsom: status sendes, og opvarmningen kører videre.
        }
    }

    /// <summary>
    /// Som GlobalExceptionHandler: logges én gang (Error ved 5xx, Warning ved 4xx), og statuskoden kommer fra exceptionen.
    /// Beskeden er en tekst uden interne detaljer. Den tekniske besked (Detail) får kun administratorer og Development,
    /// og ukendte exceptions får den kun i Development.
    /// </summary>
    private async Task SendErrorAsync(RealtimeChannel channel, string replyTo, Guid? messageId, Exception exception, bool isAdmin, CancellationToken connectionToken)
    {
        var (status, known) = exception switch
        {
            AiServerException ex => ((int)ex.StatusCode, true),
            ConnectionSecretException => (StatusCodes.Status500InternalServerError, true),
            _ => (StatusCodes.Status500InternalServerError, false)
        };

        logger.Log(status >= StatusCodes.Status500InternalServerError ? LogLevel.Error : LogLevel.Warning,
            exception, "Unhandled exception while processing realtime message {MessageType}", replyTo);

        var detail = environment.IsDevelopment() || (known && isAdmin) ? exception.Message : null;
        await TrySendAsync(channel, RealtimeMapper.ToErrorMessageDto(status, replyTo, messageId, detail, exception is AiServerException), connectionToken);
    }

    private static async Task TrySendAsync(RealtimeChannel channel, object message, CancellationToken connectionToken)
    {
        try
        {
            if (channel.State == WebSocketState.Open)
            {
                await channel.SendJsonAsync(message, connectionToken);
            }
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or ObjectDisposedException or IOException)
        {
            // Forbindelsen er lukket. Der er ingen at give besked.
        }
    }

    private static IncomingMessageDto? Parse(byte[] payload)
    {
        try
        {
            return JsonSerializer.Deserialize<IncomingMessageDto>(payload, Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
