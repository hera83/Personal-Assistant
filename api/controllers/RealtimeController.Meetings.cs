using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Threading.Channels;
using api.Data.Models;
using api.Dtos.Realtime;
using api.Infrastructure.Logging;
using api.Infrastructure.Meetings;
using api.Infrastructure.Realtime;
using api.Managers.Conversations.Dtos;
using api.Managers.Conversations.Interfaces;
using api.Managers.Meetings.Dtos;
using api.Managers.Meetings.Interfaces;
using api.Tools;

namespace api.Controllers;

/// <summary>
/// Møder på realtidskanalen (step 15). meeting_start, meeting_pause, meeting_resume, meeting_stop og lyden under et møde går til
/// møde-manageren, og et spørgsmål til assistenten (dens navn blev sagt) går til samtale-manageren, som planen bestemmer (step 15,
/// Beslutninger). Lyden skrives til optagelsen direkte (MeetingRecordings), fordi den kommer hvert 20. ms. Ytringerne transskriberes én ad
/// gangen i baggrunden, også efter at forbindelsen er faldet, så intet går tabt, og optagelsen lever videre, til browseren tager den op igen.
/// En ytring i et møde kan aldrig godkende en handling: kun confirmation_response fra skærmen kan.
/// </summary>
public partial class RealtimeController
{
    // Til MeetingSession: parametrene i den primære constructor er ikke medlemmer, som en indlejret klasse kan nå.
    private IServiceScopeFactory Scopes => scopeFactory;
    private VoiceActivity Voice => voiceActivity;
    private IConfiguration Configuration => configuration;
    private ILogger<RealtimeController> Logger => logger;
    private MeetingRecordings Recordings => meetingRecordings;

    /// <summary>Ytringerne i et møde transskriberes færdig, også når forbindelsen er faldet, men ikke når appen lukker.</summary>
    private CancellationToken Stopping => lifetime.ApplicationStopping;

    private sealed class MeetingSession(
        RealtimeController controller,
        RealtimeChannel channel,
        Guid userId,
        bool isAdmin,
        Guid meetingId,
        ConcurrentDictionary<string, TaskCompletionSource<bool>> confirmations,
        CancellationToken connectionToken) : IAsyncDisposable
    {
        private readonly Channel<MeetingAudioSegment> _segments = Channel.CreateUnbounded<MeetingAudioSegment>(new UnboundedChannelOptions { SingleReader = true });
        private Task _transcriber = Task.CompletedTask;
        private Task _warmUp = Task.CompletedTask;
        private readonly CancellationTokenSource _warmUpCancellation = CancellationTokenSource.CreateLinkedTokenSource(connectionToken);
        private Task _answer = Task.CompletedTask;
        private CancellationTokenSource? _answerCancellation;
        private IDisposable? _voice;
        private MeetingRecording? _recording;
        private int _attachment;
        private bool _speechUnavailableSent;

        // Assistentens eget svar høres af mikrofonen. Indtil det er læst op, udløser navnet ikke et nyt svar.
        private long _quietUntilMs;

        public Guid MeetingId { get; } = meetingId;

        /// <summary>Optager (ikke pause): lyden fra mikrofonen hører til mødet.</summary>
        public bool Recording => _recording is { Paused: false } && !TakenOver;

        /// <summary>
        /// En nyere forbindelse (en anden fane eller enhed, eller browseren efter en tabt forbindelse) har taget optagelsen. Lyden herfra
        /// kommer ikke med, så to mikrofoner aldrig blandes i samme fil.
        /// </summary>
        public bool TakenOver => _recording is not null && !_recording.IsCurrent(_attachment);

        public async Task<bool> StartAsync()
        {
            RecordingResultDto result;
            await using (var scope = controller.Scopes.CreateAsyncScope())
            {
                result = await scope.ServiceProvider.GetRequiredService<IMeetingManager>().StartRecordingAsync(userId, MeetingId, connectionToken);
            }

            if (result.Outcome != MeetingOutcome.Success)
            {
                await SendStatusAsync(result.Outcome == MeetingOutcome.NotFound ? "not_found" : "stopped", result.DurationMs);
                return false;
            }

            _recording = controller.Recordings.Find(MeetingId);
            _attachment = _recording?.Attach(DateTime.UtcNow) ?? 0;
            _voice = controller.Voice.Begin();
            _transcriber = Task.Run(TranscribeAsync);
            _warmUp = Task.Run(WarmUpAsync);
            if (!result.AlreadyRecording)
            {
                controller.Logger.LogAudit("StartMeetingRecording", $"Meeting:{MeetingId}", userId.ToString());
            }

            // Længden lige efter, at forbindelsen har taget optagelsen: lyd fra en ældre forbindelse kommer ikke med herefter, så browseren kan
            // sende det igen, der blev sendt på en forbindelse, der faldt, men aldrig nåede frem.
            await SendStatusAsync(result.Status == MeetingStatus.Paused ? "paused" : "recording", _recording?.DurationMs ?? result.DurationMs);
            return true;
        }

        public void Append(byte[] pcm16)
        {
            foreach (var segment in _recording?.Append(pcm16, DateTime.UtcNow, _attachment) ?? [])
            {
                _segments.Writer.TryWrite(segment);
            }
        }

        /// <summary>Siger til browseren, at optagelsen fortsætter i en anden fane eller på en anden enhed.</summary>
        public Task SendTakenOverAsync() => SendStatusAsync("taken_over", _recording?.DurationMs ?? 0);

        public async Task PauseAsync()
        {
            var result = await WithManagerAsync(manager => manager.PauseRecordingAsync(userId, MeetingId, connectionToken));
            if (result.PendingSegment is not null)
            {
                _segments.Writer.TryWrite(result.PendingSegment);
            }

            await SendStatusAsync(result.Outcome == MeetingOutcome.Success ? "paused" : "stopped", result.DurationMs);
        }

        public async Task ResumeAsync()
        {
            var result = await WithManagerAsync(manager => manager.ResumeRecordingAsync(userId, MeetingId, connectionToken));
            await SendStatusAsync(result.Outcome == MeetingOutcome.Success ? "recording" : "stopped", result.DurationMs);
        }

        /// <summary>Stopper optagelsen, når ytringerne i køen er transskriberet, og svarer med filerne i mødets mappe.</summary>
        public async Task StopAsync()
        {
            _segments.Writer.TryComplete();
            await _transcriber;
            var result = await WithManagerAsync(manager => manager.StopRecordingAsync(userId, MeetingId, controller.Stopping));
            _recording = null;
            _voice?.Dispose();
            _voice = null;
            if (result.Outcome == MeetingOutcome.Success)
            {
                controller.Logger.LogAudit("StopMeetingRecording", $"Meeting:{MeetingId}", userId.ToString());
            }

            await SendStatusAsync(result.Outcome == MeetingOutcome.NotFound ? "not_found" : "stopped", result.DurationMs, result.AudioFileId, result.TranscriptFileId);
        }

        /// <summary>Forbindelsen lukker: optagelsen kører videre uden den, og ytringerne i køen transskriberes stadig.</summary>
        public async ValueTask DisposeAsync()
        {
            _recording?.Detach(DateTime.UtcNow);
            _segments.Writer.TryComplete();
            _answerCancellation?.Cancel();
            await _warmUpCancellation.CancelAsync();
            await Task.WhenAll(_transcriber, _answer, _warmUp);
            _answerCancellation?.Dispose();
            _warmUpCancellation.Dispose();
            _voice?.Dispose();
        }

        /// <summary>
        /// Indlæser modellerne til Tale ind og Tale ud, mens mødet begynder, så den første ytring ikke venter på en kold model (fundet i
        /// livetesten: 28,5 s). Stopper, når sessionen slutter. Kaster aldrig.
        /// </summary>
        private async Task WarmUpAsync()
        {
            try
            {
                await using var scope = controller.Scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IMeetingManager>().WarmUpAsync(_warmUpCancellation.Token);
                // Systembeskeden til svar i mødet, så det første svar, når navnet bliver sagt, ikke venter på den (step 24).
                await scope.ServiceProvider.GetRequiredService<IConversationManager>().PrimeAsync(userId, spoken: true, meeting: true, cancellationToken: _warmUpCancellation.Token);
            }
            catch (OperationCanceledException) when (_warmUpCancellation.IsCancellationRequested)
            {
                // Mødet stoppede, eller forbindelsen faldt, mens modellerne blev indlæst.
            }
            catch (Exception ex)
            {
                controller.Logger.LogError(ex, "Warm-up for meeting {MeetingId} failed", MeetingId);
            }
        }

        /// <summary>Skriver ytringerne ned én ad gangen, til køen er lukket, eller appen lukker. Kaster aldrig.</summary>
        private async Task TranscribeAsync()
        {
            try
            {
                await TranscribeQueueAsync();
            }
            catch (OperationCanceledException) when (controller.Stopping.IsCancellationRequested)
            {
                // Appen lukker. Lyden ligger i filen, og mødet afsluttes ved næste opstart.
            }
        }

        private async Task TranscribeQueueAsync()
        {
            await foreach (var segment in _segments.Reader.ReadAllAsync(controller.Stopping))
            {
                try
                {
                    TranscribedSegmentDto result;
                    await using (var scope = controller.Scopes.CreateAsyncScope())
                    {
                        result = await scope.ServiceProvider.GetRequiredService<IMeetingManager>()
                            .TranscribeSegmentAsync(userId, MeetingId, segment, findQuestion: segment.StartMs >= Interlocked.Read(ref _quietUntilMs),
                                controller.Stopping);
                    }

                    if (result.Outcome is MeetingTranscriptionOutcome.NoModel or MeetingTranscriptionOutcome.ServerInactive)
                    {
                        if (!_speechUnavailableSent)
                        {
                            _speechUnavailableSent = true;
                            await TrySendAsync(channel, RealtimeMapper.ToMeetingSpeechUnavailableErrorMessageDto(result.Outcome), connectionToken);
                        }

                        continue;
                    }

                    if (result.Segment is null)
                    {
                        continue;
                    }

                    // Det stille tidsrum tjekkes igen her: et svar kan være sluttet, mens ytringen blev transskriberet.
                    await TrySendAsync(channel, result.Segment.ToMeetingSegmentMessageDto(), connectionToken);
                    if (result.WakeQuestion is { } question && _answer.IsCompleted && segment.StartMs >= Interlocked.Read(ref _quietUntilMs) &&
                        channel.State == WebSocketState.Open)
                    {
                        _answerCancellation?.Dispose();
                        _answerCancellation = CancellationTokenSource.CreateLinkedTokenSource(connectionToken);
                        _answer = AnswerAsync(question, segment.EndMs, _answerCancellation.Token);
                    }
                }
                catch (OperationCanceledException) when (controller.Stopping.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    // Lyden ligger i filen, så en ytring, der ikke kunne skrives ned, kan transskriberes igen senere (step 16).
                    await controller.SendErrorAsync(channel, RealtimeMessageTypes.MeetingStart, null, ex, isAdmin, connectionToken);
                }
            }
        }

        /// <summary>Svaret, når nogen sagde assistentens navn: kort, med tale og uden at kunne godkendes med stemmen. Kaster aldrig.</summary>
        private async Task AnswerAsync(string question, long atMs, CancellationToken answerToken)
        {
            Guid? messageId = null;
            long audioBytes = 0;
            var sampleRate = 0;
            var timeout = ToolSettings.From(controller.Configuration).ConfirmationTimeout;
            Task<bool> ConfirmAsync(ToolConfirmationDto request, CancellationToken token) =>
                ConfirmToolCallAsync(channel, confirmations, request, timeout, token, connectionToken);
            // Forslagene under mødet venter, og et udtræk, der kører, stoppes, så svaret har modellen (step 17).
            using var answering = controller.Voice.BeginAnswer();
            try
            {
                await channel.SendJsonAsync(RealtimeMapper.ToMeetingWakeMessageDto(MeetingId, question, atMs), connectionToken);
                await using var scope = controller.Scopes.CreateAsyncScope();
                var conversations = scope.ServiceProvider.GetRequiredService<IConversationManager>();
                await foreach (var answerEvent in conversations.AnswerInMeetingAsync(userId, MeetingId, question, atMs, ConfirmAsync, answerToken))
                {
                    messageId = answerEvent.AssistantMessageId ?? messageId;
                    switch (answerEvent.Kind)
                    {
                        case ConversationEventKind.Audio:
                            audioBytes += answerEvent.Audio.Length;
                            await channel.SendAsync(answerEvent.Audio, WebSocketMessageType.Binary, connectionToken);
                            continue;
                        case ConversationEventKind.AudioStart:
                            sampleRate = answerEvent.SampleRate ?? 0;
                            break;
                        case ConversationEventKind.Rejected:
                            await channel.SendJsonAsync(RealtimeMapper.ToErrorMessageDto(answerEvent.Rejection!.Value), connectionToken);
                            continue;
                    }

                    await channel.SendJsonAsync(answerEvent.ToRealtimeMessageDto(), connectionToken);
                }
            }
            catch (OperationCanceledException) when (answerToken.IsCancellationRequested)
            {
                await TrySendAsync(channel, RealtimeMapper.ToAssistantDoneMessageDto(messageId, ConversationMessageStatus.Cancelled), connectionToken);
            }
            catch (Exception ex) when (ex is WebSocketException || (ex is IOException && channel.State != WebSocketState.Open))
            {
                // Klienten forsvandt midt i svaret.
            }
            catch (Exception ex)
            {
                await controller.SendErrorAsync(channel, RealtimeMessageTypes.MeetingStart, messageId, ex, isAdmin, connectionToken);
            }
            finally
            {
                // Svaret læses op i browseren efter det er sendt. Navnet i det, mikrofonen hører imens, udløser ikke et nyt svar.
                var audioMs = sampleRate > 0 ? audioBytes * 1000 / (sampleRate * 2) : 0;
                Interlocked.Exchange(ref _quietUntilMs, (_recording?.DurationMs ?? atMs) + audioMs + 1500);
            }
        }

        private async Task<T> WithManagerAsync<T>(Func<IMeetingManager, Task<T>> action)
        {
            await using var scope = controller.Scopes.CreateAsyncScope();
            return await action(scope.ServiceProvider.GetRequiredService<IMeetingManager>());
        }

        private Task SendStatusAsync(string state, long durationMs, Guid? audioFileId = null, Guid? transcriptFileId = null) =>
            TrySendAsync(channel, RealtimeMapper.ToMeetingStatusMessageDto(MeetingId, state, durationMs, audioFileId, transcriptFileId), connectionToken);
    }
}
