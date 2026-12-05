using System.Net.WebSockets;

namespace api.Infrastructure.Realtime;

/// <summary>
/// Oplæsningen af et dokument på én realtidsforbindelse (step 56). Der er højst én oplæsning ad gangen: en ny afløser den gamle, som slutter
/// som stoppet. Serveren holder sig få sætninger (ReadAloud:SentencesAhead) foran browseren: en sætning laves til lyd og sendes først, når
/// browseren har spillet nok af de forrige (read_aloud_played). Så kan pause og stop virke med det samme, og der bruges ikke tid på lyd, der
/// aldrig bliver spillet. Lyden til hver sætning er en samlet blok (audio_start med readId, rammerne og audio_end), og et svar, der læses op,
/// venter på, at blokken er sendt (en fælles lås), så rammerne aldrig blandes. Når et svar begynder at tale, holder oplæsningen pause, medmindre
/// svaret selv startede eller fortsatte den. Så venter den, til svaret er færdigt. Lukkes forbindelsen, stopper oplæsningen uden at sende mere.
/// Spring over (step 61) springer resten af den del over, der læses nu, og fortsætter efter den (SkipAsync).
/// </summary>
public sealed class ReadAloudSession(
    Func<ReadAloudEvent, Task> send,
    Func<string, CancellationToken, Task<ReadAloudAudio?>> synthesize,
    AssistantSpeech assistantSpeech,
    int sentencesAhead,
    Func<bool> meetingActive,
    ILogger logger,
    CancellationToken connectionToken) : IAsyncDisposable
{
    public const int DefaultSentencesAhead = 3;
    public const int MaxSentencesAhead = 20;

    /// <summary>Rammernes længde, som svarenes oplæsning.</summary>
    public const int AudioChunkMs = 100;

    /// <summary>En sætning, der ikke gav lyd, bliver mindst så lang en stilhed, så browseren stadig melder den spillet.</summary>
    public const int MinSentenceMs = 200;

    /// <summary>
    /// Så længe huskes det, at brugeren er spurgt om et dokument (step 60). Kalder modellen igen uden svar inden for den tid, læses dokumentet
    /// op uden at spørge igen, så assistenten ikke spørger i ring.
    /// </summary>
    public static readonly TimeSpan AskedFor = TimeSpan.FromMinutes(10);

    private readonly int _ahead = Math.Clamp(sentencesAhead, 1, MaxSentencesAhead);
    private readonly Lock _lock = new();

    // Lyden fra en oplæsning og et svar sendes aldrig på samme tid. Et svar har låsen fra audio_start til audio_end.
    private readonly SemaphoreSlim _audioGate = new(1, 1);
    private object? _gateOwner;

    // Spring over fra knappen og fra assistenten på samme tid sker ét ad gangen.
    private readonly SemaphoreSlim _skipGate = new(1, 1);
    private Reading? _reading;
    private bool _disposed;

    // Dokumenterne, brugeren er spurgt om på forbindelsen, og hvornår (Environment.TickCount64).
    private readonly Dictionary<Guid, long> _asked = [];

    /// <summary>Et møde optages på forbindelsen. Så kan der ikke startes en oplæsning.</summary>
    public bool MeetingActive => meetingActive();

    /// <summary>Oplæsningen lige nu, eller null.</summary>
    public ReadAloudStatus? Current
    {
        get
        {
            lock (_lock)
            {
                return _reading is null ? null : StatusLocked(_reading);
            }
        }
    }

    /// <summary>Brugeren er spurgt, om noget i dokumentet skal springes over (step 60).</summary>
    public void MarkAsked(Guid fileId)
    {
        lock (_lock)
        {
            _asked[fileId] = Environment.TickCount64;
        }
    }

    /// <summary>Oplæsningen af dokumentet er startet: spørgsmålet er besvaret, så næste gang må der spørges igen (askAgain, et ændret dokument).</summary>
    public void ClearAsked(Guid fileId)
    {
        lock (_lock)
        {
            _asked.Remove(fileId);
        }
    }

    /// <summary>Dokumenterne, brugeren er spurgt om inden for AskedFor.</summary>
    public IReadOnlyCollection<Guid> RecentlyAsked()
    {
        var oldest = Environment.TickCount64 - (long)AskedFor.TotalMilliseconds;
        lock (_lock)
        {
            foreach (var old in _asked.Where(x => x.Value < oldest).Select(x => x.Key).ToList())
            {
                _asked.Remove(old);
            }

            return [.. _asked.Keys];
        }
    }

    /// <summary>Starter oplæsningen af dokumentet. En oplæsning i gang stoppes først. heldBy er svaret, der starter den: den venter, til svaret er færdigt.</summary>
    public async Task<ReadAloudStatus?> StartAsync(ReadAloudDocument document, object? heldBy)
    {
        await StopCurrentAsync();

        // Et Spring over venter, til pumpen er startet, så der aldrig kører to pumper.
        await _skipGate.WaitAsync();
        try
        {
            var reading = new Reading(document, heldBy, connectionToken);
            lock (_lock)
            {
                if (_disposed || _reading is not null)
                {
                    reading.Dispose();
                    return null;
                }

                _reading = reading;
                reading.NewStep();
            }

            await SendAsync(new ReadAloudEvent
            {
                Kind = ReadAloudEventKind.Start,
                ReadId = reading.ReadId,
                FileId = document.FileId,
                Path = document.Path,
                Name = document.Name,
                Sentences = document.Sentences.Count,
                Skipping = document.AllSkipping,
                Part = PartAt(document, 0)
            });
            reading.Pump = Task.Run(() => PumpAsync(reading), CancellationToken.None);
            return Status(reading);
        }
        finally
        {
            _skipGate.Release();
        }
    }

    /// <summary>
    /// Pause, fortsæt, spring over eller stop. readId er klientens oplæsning (knapperne): passer den ikke, sker der intet. heldBy er svaret,
    /// der fortsætter oplæsningen (også efter Spring over): den venter, til svaret er færdigt. null, når der ingen oplæsning er.
    /// </summary>
    public async Task<ReadAloudStatus?> ControlAsync(ReadAloudAction action, Guid? readId = null, object? heldBy = null)
    {
        if (action == ReadAloudAction.Skip)
        {
            return await SkipAsync(readId, heldBy);
        }

        Reading? reading;
        lock (_lock)
        {
            reading = _reading;
            if (reading is null || (readId is not null && readId != reading.ReadId))
            {
                return null;
            }

            switch (action)
            {
                case ReadAloudAction.Pause:
                    reading.Paused = true;
                    break;
                case ReadAloudAction.Resume:
                    reading.Paused = false;
                    reading.HeldBy = heldBy;
                    break;
            }
        }

        if (action == ReadAloudAction.Stop)
        {
            var status = Status(reading);
            return await StopCurrentAsync(reading.ReadId) ? status : null;
        }

        reading.Signal();
        await SendProgressAsync(reading);
        return Status(reading);
    }

    /// <summary>
    /// Spring over (step 61): resten af den del, der læses nu, springes over. Er det en tabel, indholdsfortegnelsen, kildelisten eller et
    /// bilag, fortsætter oplæsningen efter delen, ellers ved næste overskrift (et afsnit varer fra overskrift til overskrift). Pumpen stopper
    /// den sætning, den laver eller sender, read_aloud_progress med skipped kommer før næste sætnings lyd, og oplæsningen fortsætter, også fra
    /// en pause. Er der intet efter delen, er oplæsningen færdig. Meldinger om afspillet lyd fra før springet ændrer intet, fordi en sætning
    /// ikke kan være spillet, før den er sendt (PlayedAsync).
    /// </summary>
    private async Task<ReadAloudStatus?> SkipAsync(Guid? readId, object? heldBy)
    {
        await _skipGate.WaitAsync();
        try
        {
            Reading? reading;
            ReadAloudPart? skipped;
            int target;
            lock (_lock)
            {
                reading = _reading;
                if (reading is null || (readId is not null && readId != reading.ReadId))
                {
                    return null;
                }

                var index = CurrentIndex(reading);
                skipped = PartAt(reading.Document, index);
                target = SkipTarget(reading.Document, index);
            }

            // Kun pumpens arbejde stoppes, ikke oplæsningen. En sætning, der er ved at blive sendt, får ingen audio_end.
            await reading.Step.CancelAsync();
            await WaitForPumpAsync(reading);

            ReadAloudStatus status;
            bool finished;
            lock (_lock)
            {
                // Stoppet, afløst eller fejlet imens: så er det dér, der gives besked.
                if (!ReferenceEquals(_reading, reading))
                {
                    return null;
                }

                var count = reading.Document.Sentences.Count;
                finished = target >= count;
                reading.Paused = false;
                reading.HeldBy = heldBy;
                reading.Sent = Math.Min(target, count);
                reading.Played = reading.Sent;
                if (finished)
                {
                    _reading = null;
                }
                else
                {
                    // Fremdriften sendes af den nye pumpe, før den sender lyd, så browseren smider lyden i kø væk før den næste sætning.
                    reading.NewStep();
                    var progress = ProgressLocked(reading, skipped: true);
                    reading.Pump = Task.Run(() => PumpAsync(reading, progress), CancellationToken.None);
                }

                status = StatusLocked(reading) with { Skipped = skipped, Finished = finished };
            }

            if (finished)
            {
                await FinishAsync(reading, ReadAloudEvent.Finished, null);
                reading.Dispose();
            }

            return status;
        }
        finally
        {
            _skipGate.Release();
        }
    }

    /// <summary>Browseren har spillet sætningen færdig (read_aloud_played). Når alle er spillet, er oplæsningen færdig.</summary>
    public async Task PlayedAsync(Guid readId, int index)
    {
        Reading? reading;
        bool finished;
        lock (_lock)
        {
            reading = _reading;
            if (reading is null || reading.ReadId != readId || index < 0)
            {
                return;
            }

            // Kun sætninger, der er sendt, kan være spillet.
            var played = Math.Min(Math.Max(reading.Played, index + 1), reading.Sent);
            if (played == reading.Played)
            {
                return;
            }

            reading.Played = played;
            finished = played >= reading.Document.Sentences.Count;
            if (finished)
            {
                _reading = null;
            }
        }

        if (!finished)
        {
            reading.Signal();
            await SendProgressAsync(reading);
            return;
        }

        await FinishAsync(reading, ReadAloudEvent.Finished, null);
        reading.Dispose();
    }

    /// <summary>Stopper oplæsningen i gang, fx når et møde begynder at optage. false, når der ingen var.</summary>
    public Task<bool> StopAsync() => StopCurrentAsync();

    /// <summary>
    /// Et svar begynder at læse op (audio_start). Venter, til en sætning, der sendes lige nu, er sendt, og holder låsen, til svaret er færdigt.
    /// Læses et dokument op, holder det pause, medmindre det er svaret selv, der startede eller fortsatte oplæsningen.
    /// </summary>
    public async Task BeginAnswerAudioAsync(object answerKey, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            if (ReferenceEquals(_gateOwner, answerKey))
            {
                return;
            }
        }

        await _audioGate.WaitAsync(cancellationToken);
        Reading? paused = null;
        lock (_lock)
        {
            _gateOwner = answerKey;
            if (_reading is { Paused: false } reading && !ReferenceEquals(reading.HeldBy, answerKey))
            {
                reading.Paused = true;
                paused = reading;
            }
        }

        if (paused is not null)
        {
            await SendProgressAsync(paused);
        }
    }

    /// <summary>Svaret er færdigt (eller stoppet): låsen gives fri, og en oplæsning, svaret startede eller fortsatte, går i gang.</summary>
    public void EndAnswer(object answerKey)
    {
        var release = false;
        Reading? held = null;
        lock (_lock)
        {
            if (ReferenceEquals(_gateOwner, answerKey))
            {
                _gateOwner = null;
                release = true;
            }

            if (_reading is { } reading && ReferenceEquals(reading.HeldBy, answerKey))
            {
                reading.HeldBy = null;
                held = reading;
            }
        }

        if (release)
        {
            _audioGate.Release();
        }

        held?.Signal();
    }

    public async ValueTask DisposeAsync()
    {
        Reading? reading;
        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            reading = _reading;
            _reading = null;
        }

        // Forbindelsen er lukket: oplæsningen stopper, og der sendes ikke mere.
        if (reading is not null)
        {
            await reading.Cancel.CancelAsync();
            await WaitForPumpAsync(reading);
            reading.Dispose();
        }
    }

    private async Task<bool> StopCurrentAsync(Guid? readId = null)
    {
        Reading? reading;
        lock (_lock)
        {
            reading = _reading;
            if (reading is null || (readId is not null && reading.ReadId != readId))
            {
                return false;
            }

            _reading = null;
        }

        // Sætningen, der sendes lige nu, sendes færdig, så read_aloud_end altid kommer efter den sidste lyd.
        await reading.Cancel.CancelAsync();
        await WaitForPumpAsync(reading);
        await FinishAsync(reading, ReadAloudEvent.Stopped, null);
        reading.Dispose();
        return true;
    }

    /// <summary>
    /// Laver sætningerne til lyd og sender dem, når browseren er klar til dem. Kaster aldrig. first sendes, før der sendes lyd (fremdriften
    /// efter Spring over). Pumpen stopper, når oplæsningen stopper, og når der springes over (Reading.Step).
    /// </summary>
    private async Task PumpAsync(Reading reading, ReadAloudEvent? first = null)
    {
        var token = reading.Step.Token;
        var sentences = reading.Document.Sentences;
        try
        {
            if (first is not null)
            {
                await SendAsync(first);
            }

            while (true)
            {
                int index;
                lock (_lock)
                {
                    index = reading.Sent;
                }

                if (index >= sentences.Count)
                {
                    return;
                }

                // Sætningen laves til lyd med det samme, også under pause, så den er klar, når browseren er.
                var sentence = sentences[index];
                var audio = await synthesize(sentence.ToSpeak, token);
                token.ThrowIfCancellationRequested();
                if (audio is null)
                {
                    await EndWithErrorAsync(reading, "Oplæsningen stoppede, fordi rollen Tale ud ikke er sat, eller dens server er slået fra.");
                    return;
                }

                var pcm = WithPause(audio, sentence.PauseAfterMs);
                while (true)
                {
                    await WaitUntilReadyAsync(reading, token);
                    await _audioGate.WaitAsync(token);
                    try
                    {
                        if (!CanSend(reading))
                        {
                            continue;
                        }

                        await SendSentenceAsync(reading, index, sentence.Text, audio.SampleRate, pcm, token);
                        break;
                    }
                    finally
                    {
                        _audioGate.Release();
                    }
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Stoppet, sprunget over, afløst af en ny oplæsning, eller forbindelsen er lukket.
        }
        catch (Exception ex) when (ex is WebSocketException or IOException or ObjectDisposedException)
        {
            // Forbindelsen forsvandt.
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Reading a document aloud failed at sentence {Sentence}", reading.Sent);
            await EndWithErrorAsync(reading, "Oplæsningen stoppede, fordi teksten ikke kunne laves til tale.");
        }
    }

    private async Task WaitUntilReadyAsync(Reading reading, CancellationToken token)
    {
        while (!CanSend(reading))
        {
            await reading.Wake.WaitAsync(token);
        }
    }

    /// <summary>Næste sætning må sendes: oplæsningen kører, intet svar venter på den, og browseren har højst SentencesAhead sætninger, den ikke har spillet.</summary>
    private bool CanSend(Reading reading)
    {
        lock (_lock)
        {
            return ReferenceEquals(_reading, reading) && !reading.Paused && reading.HeldBy is null && reading.Sent - reading.Played < _ahead;
        }
    }

    /// <summary>Lyden til én sætning som en samlet blok. Rammerne sendes med forbindelsens token, fordi et annulleret send lukker en WebSocket.</summary>
    private async Task SendSentenceAsync(Reading reading, int index, string text, int sampleRate, byte[] pcm, CancellationToken token)
    {
        // Sætningen huskes til ekko-filteret, ligesom svarenes (step 27).
        assistantSpeech.Add(text);
        await send(new ReadAloudEvent { Kind = ReadAloudEventKind.AudioStart, ReadId = reading.ReadId, Index = index, SampleRate = sampleRate });
        var chunkBytes = Math.Max(2, sampleRate * AudioChunkMs / 1000 * 2);
        for (var offset = 0; offset < pcm.Length && !token.IsCancellationRequested; offset += chunkBytes)
        {
            await send(new ReadAloudEvent
            {
                Kind = ReadAloudEventKind.Audio,
                ReadId = reading.ReadId,
                Index = index,
                Audio = pcm.AsMemory(offset, Math.Min(chunkBytes, pcm.Length - offset))
            });
        }

        token.ThrowIfCancellationRequested();

        // Sendt, før audio_end, så browseren aldrig melder en sætning spillet, som serveren ikke har talt med.
        lock (_lock)
        {
            reading.Sent = index + 1;
        }

        await send(new ReadAloudEvent { Kind = ReadAloudEventKind.AudioEnd, ReadId = reading.ReadId, Index = index });
    }

    /// <summary>Sætningens lyd med stilheden efter den. En sætning uden lyd bliver en kort stilhed.</summary>
    private static byte[] WithPause(ReadAloudAudio audio, int pauseAfterMs)
    {
        var bytesPerMs = Math.Max(1, audio.SampleRate / 1000) * 2;
        var silence = Math.Max(0, pauseAfterMs) * bytesPerMs;
        var minimum = MinSentenceMs * bytesPerMs;
        var length = Math.Max(audio.Pcm16.Length + silence, minimum);
        length -= length % 2;
        var pcm = new byte[length];
        audio.Pcm16.AsSpan(0, Math.Min(audio.Pcm16.Length, length)).CopyTo(pcm);
        return pcm;
    }

    /// <summary>Pumpen slutter oplæsningen med en fejl. Er den allerede stoppet eller afløst, er det den, der stoppede, der giver besked.</summary>
    private async Task EndWithErrorAsync(Reading reading, string message)
    {
        lock (_lock)
        {
            if (!ReferenceEquals(_reading, reading))
            {
                return;
            }

            _reading = null;
        }

        await FinishAsync(reading, ReadAloudEvent.Failed, message);
        reading.Dispose();
    }

    private Task FinishAsync(Reading reading, string reason, string? message) =>
        SendAsync(new ReadAloudEvent { Kind = ReadAloudEventKind.End, ReadId = reading.ReadId, Reason = reason, Message = message });

    private Task SendProgressAsync(Reading reading)
    {
        ReadAloudEvent progress;
        lock (_lock)
        {
            progress = ProgressLocked(reading, skipped: false);
        }

        return SendAsync(progress);
    }

    private static ReadAloudEvent ProgressLocked(Reading reading, bool skipped)
    {
        var index = CurrentIndex(reading);
        return new ReadAloudEvent
        {
            Kind = ReadAloudEventKind.Progress,
            ReadId = reading.ReadId,
            Index = index,
            Sentences = reading.Document.Sentences.Count,
            State = reading.Paused ? ReadAloudEvent.Paused : ReadAloudEvent.Playing,
            Part = PartAt(reading.Document, index),
            Skipped = skipped
        };
    }

    /// <summary>Beskeder (ikke lyd) sendes med forbindelsens token. Er forbindelsen lukket, er der ingen at give besked.</summary>
    private async Task SendAsync(ReadAloudEvent readAloudEvent)
    {
        try
        {
            await send(readAloudEvent);
        }
        catch (Exception ex) when (ex is WebSocketException or IOException or ObjectDisposedException or OperationCanceledException)
        {
        }
    }

    private static async Task WaitForPumpAsync(Reading reading)
    {
        try
        {
            await reading.Pump;
        }
        catch (Exception)
        {
            // Pumpen kaster ikke. Er den alligevel fejlet, er der intet at gøre her.
        }
    }

    private ReadAloudStatus Status(Reading reading)
    {
        lock (_lock)
        {
            return StatusLocked(reading);
        }
    }

    private static ReadAloudStatus StatusLocked(Reading reading)
    {
        var index = CurrentIndex(reading);
        return new(reading.ReadId, reading.Document.Path, reading.Document.Name, index, reading.Document.Sentences.Count, reading.Paused,
            PartAt(reading.Document, index));
    }

    /// <summary>Sætningen, der læses nu: antallet, der er spillet færdig, men højst den sidste.</summary>
    private static int CurrentIndex(Reading reading) => Math.Min(reading.Played, Math.Max(0, reading.Document.Sentences.Count - 1));

    /// <summary>Den inderste del, sætningen ligger i (step 59), eller null.</summary>
    private static ReadAloudPart? PartAt(ReadAloudDocument document, int index) =>
        index >= 0 && index < document.Sentences.Count && document.Sentences[index].Part is var part && part >= 0 && part < document.AllParts.Count
            ? document.AllParts[part]
            : null;

    /// <summary>
    /// Sætningen, oplæsningen fortsætter ved, når der springes over ved index: efter den inderste del, den ligger i. Et afsnit varer til næste
    /// overskrift, og en tabel, indholdsfortegnelsen, kildelisten og et bilag til deres sidste sætning. Uden en del: næste afsnit. Lig med
    /// antallet af sætninger, når der ikke er mere.
    /// </summary>
    private static int SkipTarget(ReadAloudDocument document, int index)
    {
        if (PartAt(document, index) is { } part)
        {
            return Math.Max(index + 1, part.LastSentence + 1);
        }

        return document.AllParts.Where(x => x.Parent is null && x.FirstSentence > index).Select(x => x.FirstSentence)
            .DefaultIfEmpty(document.Sentences.Count).Min();
    }

    private sealed class Reading(ReadAloudDocument document, object? heldBy, CancellationToken connectionToken) : IDisposable
    {
        public Guid ReadId { get; } = Guid.NewGuid();
        public ReadAloudDocument Document { get; } = document;
        public CancellationTokenSource Cancel { get; } = CancellationTokenSource.CreateLinkedTokenSource(connectionToken);

        private CancellationTokenSource? _step;

        /// <summary>
        /// Pumpens arbejde lige nu (step 61): Spring over stopper den og starter en ny pumpe. Er koblet til Cancel, så den også stopper, når
        /// oplæsningen stopper. Laves af NewStep, før den første pumpe starter.
        /// </summary>
        public CancellationTokenSource Step => _step ?? throw new InvalidOperationException("Pumpen har ikke fået et token (NewStep).");

        public SemaphoreSlim Wake { get; } = new(0);
        public Task Pump { get; set; } = Task.CompletedTask;
        public bool Paused { get; set; }
        public object? HeldBy { get; set; } = heldBy;
        public int Sent { get; set; }
        public int Played { get; set; }

        /// <summary>Vækker pumpen, når noget har ændret sig (pause, fortsæt, spillet eller et svar, der er færdigt).</summary>
        public void Signal()
        {
            if (Wake.CurrentCount == 0)
            {
                Wake.Release();
            }
        }

        /// <summary>En ny pumpe får sit eget token. Kun når den gamle pumpe er færdig.</summary>
        public void NewStep()
        {
            _step?.Dispose();
            _step = CancellationTokenSource.CreateLinkedTokenSource(Cancel.Token);
        }

        /// <summary>Kun når pumpen er færdig (eller selv afslutter), så ingen annullerer en kilde, der er frigivet.</summary>
        public void Dispose()
        {
            _step?.Dispose();
            Cancel.Dispose();
        }
    }
}
