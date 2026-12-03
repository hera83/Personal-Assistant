using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using api.Extensions;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Infrastructure.Connections;
using api.Managers.Conversations.Dtos;
using api.Repositories.UserSettings;

namespace api.Managers.Conversations;

/// <summary>
/// Tale (step 12): tale ind med rollen Tale ind og oplæsning af svaret med rollen Tale ud sætning for sætning, mens svaret streames,
/// så den første lyd kommer efter den første sætning (tale-spiket, step 02). Lyden behandles kun i hukommelsen og gemmes aldrig.
/// Kun teksten gemmes som beskeder, og brugerens talte beskeder får kilden voice.
/// </summary>
public partial class ConversationManager
{
    /// <summary>Kortere lyd end det er ikke tale (fx et klik eller et host).</summary>
    public const int MinUtteranceMs = 250;

    /// <summary>Den længste ytring i ét kald til tale ind (ca. 60 s i spiket). Længere lyd skæres af.</summary>
    public const int MaxUtteranceMs = 60_000;

    /// <summary>Det, assistenten siger, når et værktøj går i gang, så der ikke er stille, mens det kører.</summary>
    public const string WaitMessage = "Et øjeblik.";

    /// <summary>Lyden gives videre i bidder på 100 ms (spiket).</summary>
    private const int AudioChunkMs = 100;

    public async Task<TranscriptionResultDto> TranscribeAsync(Guid userId, ReadOnlyMemory<byte> pcm16, bool answer = false, string? assistantSaid = null,
        CancellationToken cancellationToken = default)
    {
        var maxBytes = MaxUtteranceMs / 1000 * PcmAudioHelper.SpeechInSampleRate * 2;
        if (pcm16.Length > maxBytes)
        {
            pcm16 = pcm16[..maxBytes];
        }

        var audioMs = PcmAudioHelper.DurationMs(pcm16.Length, PcmAudioHelper.SpeechInSampleRate);
        if (audioMs < MinUtteranceMs)
        {
            return new TranscriptionResultDto { Outcome = TranscriptionOutcome.Empty, Reason = TranscriptionReasons.TooShort, AudioMs = audioMs };
        }

        var peakDbfs = PcmAudioHelper.PeakDbfs(pcm16.Span);

        var selection = await modelRoles.GetSelectionAsync(AiModelRoles.SpeechIn, cancellationToken);
        if (selection is null || !selection.ServerIsActive)
        {
            return new TranscriptionResultDto
            {
                Outcome = selection is null ? TranscriptionOutcome.NoModel : TranscriptionOutcome.ServerInactive,
                AudioMs = audioMs,
                ModelName = selection?.ModelName
            };
        }

        var adapter = adapters.Get(selection.ServerType);
        var model = await aiServerModels.GetByIdAsync(selection.AiServerModelId, cancellationToken);
        var stopwatch = Stopwatch.StartNew();
        var result = await adapter.TranscribeAsync(Connection(selection), new AiTranscriptionRequestDto
        {
            Model = selection.ModelName,
            // Browseren skruer ikke op for lyden, så en stille mikrofon jævnes ud her.
            Wav = PcmAudioHelper.ToWav(PcmAudioHelper.Normalize(pcm16.Span), PcmAudioHelper.SpeechInSampleRate),
            Language = AiSpeech.Language,
            Instructions = answer ? AiSpeech.DanishAnswerTranscriptionInstructions : AiSpeech.DanishTranscriptionInstructions,
            ContextLength = ContextLength(adapter, selection),
            KeepAlive = KeepAlive(adapter, selection),

            // Tænkning slås fra, så svaret kun er det, der blev sagt.
            Think = model?.Capabilities.Contains(AiModelCapabilities.Thinking) == true ? false : null
        }, cancellationToken);

        var text = SpeechText.CleanTranscript(result.Text);
        var durationMs = (int)stopwatch.ElapsedMilliseconds;

        // Modellen finder på tekst til støj og ekko (step 27): sprog, gentagelser og tekstning, og assistentens egen stemme.
        var (outcome, reason) = Judge(text, answer, assistantSaid);
        if (outcome != TranscriptionOutcome.Ok)
        {
            text = string.Empty;
        }

        // Kun længder, tider, niveau og udfald i loggen, aldrig det, brugeren sagde (logging.md regel 5).
        logger.LogInformation("Speech in: {AudioMs} ms of audio transcribed in {DurationMs} ms with {Model} (peak {PeakDbfs:0} dBFS, {Outcome} {Reason})",
            audioMs, durationMs, selection.ModelName, peakDbfs, outcome, reason ?? "-");
        return new TranscriptionResultDto
        {
            Outcome = outcome,
            Reason = reason,
            Text = text,
            AudioMs = audioMs,
            DurationMs = durationMs,
            ModelName = selection.ModelName,
            PeakDbfs = peakDbfs,
            ConfirmationAnswer = text.Length == 0 ? null : SpeechConfirmation.Parse(text)
        };
    }

    /// <summary>
    /// Er teksten en besked fra brugeren? Ekko sammenlignes kun, når ytringen begyndte, mens assistenten talte (assistantSaid er sat),
    /// og ikke, når den er svaret på en bekræftelse (et kort "ja" eller "nej").
    /// </summary>
    private static (TranscriptionOutcome Outcome, string? Reason) Judge(string text, bool answer, string? assistantSaid)
    {
        if (text.Length == 0)
        {
            return (TranscriptionOutcome.Empty, TranscriptionReasons.NoSpeech);
        }

        var verdict = TranscriptGuard.Check(text);
        if (verdict != TranscriptVerdict.Ok)
        {
            return (TranscriptionOutcome.Filtered, verdict switch
            {
                TranscriptVerdict.NotDanish => TranscriptionReasons.NotDanish,
                TranscriptVerdict.Repeats => TranscriptionReasons.Repeats,
                _ => TranscriptionReasons.Credit
            });
        }

        if (!answer && !string.IsNullOrWhiteSpace(assistantSaid) && SpeechEcho.IsEcho(text, assistantSaid))
        {
            return (TranscriptionOutcome.Filtered, TranscriptionReasons.Echo);
        }

        return (TranscriptionOutcome.Ok, null);
    }

    public async Task<VoiceWarmUpResultDto> WarmUpVoiceAsync(bool speak = true, WarmUpReport? report = null, CancellationToken cancellationToken = default) => new()
    {
        // Den indbyggede stemme indlæses på få sekunder og kommer først. Tale ind og Samtale kan tage 30-60 s hver på en kold server.
        // Stemmen indlæses kun, når svarene læses op (step 48): uden oplæsning er den ikke nødvendig, og Skipped tæller som klar.
        SpeechOut = speak ? await TryWarmUpAsync(AiModelRoles.SpeechOut, report, cancellationToken) : new WarmUpResultDto { Outcome = WarmUpOutcome.Skipped },
        SpeechIn = await TryWarmUpAsync(AiModelRoles.SpeechIn, report, cancellationToken),
        Chat = await TryWarmUpAsync(AiModelRoles.Chat, report, cancellationToken)
    };

    /// <summary>
    /// Som Test modeller er en server, der ikke svarer, et forventet udfald for den enkelte rolle, så de andre roller stadig varmes op
    /// (aiservers.md regel 18 og connections.md regel 9).
    /// </summary>
    private async Task<WarmUpResultDto> TryWarmUpAsync(string role, WarmUpReport? report, CancellationToken cancellationToken)
    {
        try
        {
            return await WarmUpRoleAsync(role, report, cancellationToken);
        }
        catch (Exception ex) when (ex is AiServerException or ConnectionSecretException)
        {
            logger.LogWarning(ex, "Warm-up of the model role {Role} failed", role);
            return new WarmUpResultDto { Outcome = WarmUpOutcome.Failed, Error = ex.Message };
        }
    }

    /// <summary>
    /// Svaret med oplæsning: samtalen kører i én opgave, og sætningerne læses op i en anden, efterhånden som de bliver hele.
    /// Begge skriver hændelserne i samme kanal, som kalderen læser i rækkefølge. Stopper kalderen (eller svaret annulleres),
    /// stoppes begge, og der ventes på dem, så scopet ikke lukkes, mens de kører.
    /// </summary>
    /// <summary>
    /// Læser et svar op sætning for sætning, mens det streames. answer laver svaret (en samtale eller et møde) med den bekræftelse, den får.
    /// Med confirmByVoice spørger assistenten højt og kan få et ja eller nej med stemmen. Uden (i møder) siger den, at handlingen skal
    /// godkendes på skærmen, så en deltagers stemme aldrig kan godkende noget.
    /// </summary>
    private async IAsyncEnumerable<ConversationEventDto> SpeakAnswerAsync(Guid userId,
        Func<Func<ToolConfirmationDto, CancellationToken, Task<bool>>?, CancellationToken, IAsyncEnumerable<ConversationEventDto>> answer,
        Func<ToolConfirmationDto, CancellationToken, Task<bool>>? confirmAsync, bool confirmByVoice,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var target = await SpeechTargetAsync(userId, cancellationToken);
        if (target is null)
        {
            // Uden Tale ud svares der som tekst, og klienten får besked én gang.
            yield return new ConversationEventDto
            {
                Kind = ConversationEventKind.AudioError,
                Text = "Svaret kan ikke læses op, fordi rollen Tale ud ikke er sat, eller dens server er slået fra."
            };
            await foreach (var conversationEvent in answer(confirmAsync, cancellationToken))
            {
                yield return conversationEvent;
            }

            yield break;
        }

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var output = Channel.CreateUnbounded<ConversationEventDto>(new UnboundedChannelOptions { SingleReader = true });
        var sentences = Channel.CreateUnbounded<string>(new UnboundedChannelOptions { SingleReader = true });
        Guid? messageId = null;

        // En bekræftelse læses op, før kortet vises, så brugeren kan svare ja eller nej med stemmen (RealtimeController).
        Func<ToolConfirmationDto, CancellationToken, Task<bool>>? confirm = confirmAsync is null
            ? null
            : (request, token) =>
            {
                sentences.Writer.TryWrite(confirmByVoice ? ConfirmationQuestion(request.Description) : ScreenConfirmationMessage(request.Description));
                return confirmAsync(request, token);
            };

        var producer = Task.Run(async () =>
        {
            var splitter = new SpeechSentenceSplitter();
            var waited = false;
            try
            {
                await foreach (var conversationEvent in answer(confirm, stop.Token))
                {
                    switch (conversationEvent.Kind)
                    {
                        case ConversationEventKind.Started:
                            messageId = conversationEvent.AssistantMessageId;
                            break;
                        case ConversationEventKind.Delta:
                            Queue(splitter.Add(conversationEvent.Text ?? string.Empty));
                            break;
                        case ConversationEventKind.ToolCall:
                            // Det, der er skrevet før kaldet, læses op, og så siger assistenten, at den arbejder.
                            Queue(splitter.Flush());
                            if (!waited)
                            {
                                waited = true;
                                sentences.Writer.TryWrite(WaitMessage);
                            }

                            break;
                        case ConversationEventKind.Done:
                            Queue(splitter.Flush());
                            break;
                    }

                    await output.Writer.WriteAsync(conversationEvent, CancellationToken.None);
                }
            }
            finally
            {
                sentences.Writer.TryComplete();
            }
        }, CancellationToken.None);

        var speaker = Task.Run(async () =>
        {
            var started = false;
            try
            {
                await foreach (var sentence in sentences.Reader.ReadAllAsync(stop.Token))
                {
                    var spoken = SpeechText.FromMarkdown(sentence);
                    if (spoken.Length == 0)
                    {
                        continue;
                    }

                    var audio = await target.Adapter.SynthesizeAsync(target.Connection,
                        new AiSpeechRequestDto { Model = target.Voice, Text = spoken, Speed = target.Rate }, stop.Token);
                    if (audio.Pcm16.Length == 0)
                    {
                        continue;
                    }

                    if (!started)
                    {
                        started = true;
                        await output.Writer.WriteAsync(new ConversationEventDto
                        {
                            Kind = ConversationEventKind.AudioStart,
                            AssistantMessageId = messageId,
                            SampleRate = audio.SampleRate
                        }, CancellationToken.None);
                    }

                    var chunkBytes = Math.Max(2, audio.SampleRate * AudioChunkMs / 1000 * 2);
                    for (var offset = 0; offset < audio.Pcm16.Length; offset += chunkBytes)
                    {
                        stop.Token.ThrowIfCancellationRequested();
                        await output.Writer.WriteAsync(new ConversationEventDto
                        {
                            Kind = ConversationEventKind.Audio,
                            AssistantMessageId = messageId,
                            Audio = audio.Pcm16.AsMemory(offset, Math.Min(chunkBytes, audio.Pcm16.Length - offset)),

                            // Det, der læses op: realtidskanalen husker det til ekko-filteret (step 27).
                            Text = offset == 0 ? spoken : null
                        }, CancellationToken.None);
                    }
                }
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested)
            {
                // Afbrudt: resten af svaret læses ikke op.
            }
            catch (AiServerException ex)
            {
                // Teksten kommer stadig. Oplæsningen stopper, og klienten får besked.
                logger.LogWarning(ex, "Speech out failed with the voice {Voice}", target.Voice);
                output.Writer.TryWrite(new ConversationEventDto { Kind = ConversationEventKind.AudioError, AssistantMessageId = messageId, Text = "Svaret kunne ikke læses op." });
            }
            finally
            {
                if (started)
                {
                    output.Writer.TryWrite(new ConversationEventDto { Kind = ConversationEventKind.AudioEnd, AssistantMessageId = messageId });
                }
            }
        }, CancellationToken.None);

        // Kanalen lukkes, når begge er færdige. En fejl i samtalen går videre til kalderen, ligesom uden oplæsning.
        _ = Task.WhenAll(producer, speaker).ContinueWith(task => output.Writer.TryComplete(
                task.IsFaulted ? task.Exception!.InnerExceptions[0] : task.IsCanceled ? new OperationCanceledException(cancellationToken) : null),
            CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);

        try
        {
            await foreach (var conversationEvent in output.Reader.ReadAllAsync(CancellationToken.None))
            {
                yield return conversationEvent;
            }
        }
        finally
        {
            stop.Cancel();
            try
            {
                await Task.WhenAll(producer, speaker);
            }
            catch (Exception)
            {
                // Fejlen er allerede givet videre gennem kanalen.
            }
        }

        void Queue(IReadOnlyList<string> items)
        {
            foreach (var item in items)
            {
                sentences.Writer.TryWrite(item);
            }
        }
    }

    /// <summary>Serveren og stemmen til oplæsning: rollen Tale ud med brugerens stemme og hastighed. null, når der ingen er.</summary>
    private async Task<SpeechTarget?> SpeechTargetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var selection = await modelRoles.GetSelectionAsync(AiModelRoles.SpeechOut, cancellationToken);
        if (selection is null || !selection.ServerIsActive)
        {
            return null;
        }

        var adapter = adapters.Get(selection.ServerType);
        if (!adapter.CapabilitiesFor(selection.ServerCapabilities).HasFlag(AiServerCapabilities.TextToSpeech))
        {
            return null;
        }

        // Brugerens egen stemme bruges, når den stadig er aktiveret på samme server. Ellers rollens.
        var settings = await userSettings.GetAsync(userId, cancellationToken);
        var voice = selection.ModelName;
        if (!string.IsNullOrWhiteSpace(settings.Voice) && settings.Voice != voice &&
            await aiServerModels.FindAsync(selection.AiServerId, settings.Voice, cancellationToken) is { } chosen &&
            chosen.Capabilities.Contains(AiModelCapabilities.Speech))
        {
            voice = chosen.Name;
        }

        return new SpeechTarget(adapter, Connection(selection), voice,
            Math.Clamp(settings.SpeechRate, UserSettingDefaults.MinSpeechRate, UserSettingDefaults.MaxSpeechRate));
    }

    private static string ConfirmationQuestion(string description) =>
        $"Jeg skal have din godkendelse: {description.Trim().TrimEnd('.')}. Sig ja eller nej.";

    /// <summary>I et møde: handlingen skal godkendes på skærmen af den, der ejer mødet (step 15).</summary>
    private static string ScreenConfirmationMessage(string description) =>
        $"{description.Trim().TrimEnd('.')} skal godkendes på skærmen.";

    private sealed record SpeechTarget(IAiServerAdapter Adapter, AiServerConnection Connection, string Voice, double Rate);
}
