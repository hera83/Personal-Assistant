namespace api.Infrastructure.Meetings;

/// <summary>
/// Én optagelse i gang: lydfilen (Ogg/Opus) og opdelingen i ytringer. Trådsikker. Lever videre, når forbindelsen falder, så
/// browseren kan sende den lyd, den har gemt imens, og optagelsen fortsætter i samme fil uden hul.
/// </summary>
public sealed class MeetingRecording(Guid meetingId, Guid userId, string relativePath, OggOpusRecorder writer, IMeetingSegmenter segmenter, DateTime now)
    : IDisposable
{
    private readonly object _lock = new();
    private bool _finished;

    public Guid MeetingId { get; } = meetingId;
    public Guid UserId { get; } = userId;

    /// <summary>Lydfilen relativt til app_files/.</summary>
    public string RelativePath { get; } = relativePath;

    public bool Paused { get; private set; }

    /// <summary>Seneste lyd eller handling. Står en optagelse uden forbindelse for længe, stopper statusjobbet den (MeetingRecordingWorker).</summary>
    public DateTime LastActivityAt { get; private set; } = now;

    /// <summary>Længden af det optagede uden pauser.</summary>
    public long DurationMs
    {
        get
        {
            lock (_lock)
            {
                return segmenter.ProcessedMs;
            }
        }
    }

    /// <summary>
    /// Lyd fra mikrofonen. Giver de ytringer, der er slut. Under pause eller efter stop gemmes intet, og med attachment kun lyden fra den
    /// forbindelse, der sidst tog optagelsen.
    /// </summary>
    public IReadOnlyList<MeetingAudioSegment> Append(ReadOnlySpan<byte> pcm16, DateTime now, int? attachment = null)
    {
        lock (_lock)
        {
            if (Paused || _finished || (attachment is { } current && current != _attachment))
            {
                return [];
            }

            LastActivityAt = now;
            writer.Write(pcm16);
            return segmenter.Add(pcm16);
        }
    }

    /// <summary>Pause: den ytring, der er i gang, gives videre.</summary>
    public MeetingAudioSegment? Pause(DateTime now)
    {
        lock (_lock)
        {
            Paused = true;
            LastActivityAt = now;
            return segmenter.Flush();
        }
    }

    public void Resume(DateTime now)
    {
        lock (_lock)
        {
            Paused = false;
            LastActivityAt = now;
        }
    }

    /// <summary>Antallet af forbindelser, der sender lyd til optagelsen. Uden forbindelser stopper statusjobbet den efter et stykke tid.</summary>
    public int Connections { get; private set; }

    // Den forbindelse, der sidst tog optagelsen. Kun dens lyd kommer med, så to faner eller enheder aldrig blander to mikrofoner.
    private int _attachment;

    /// <summary>En forbindelse tager optagelsen (op igen). Den nyeste forbindelse optager, og en ældre er overtaget (IsCurrent).</summary>
    public int Attach(DateTime now)
    {
        lock (_lock)
        {
            Connections++;
            LastActivityAt = now;
            return ++_attachment;
        }
    }

    /// <summary>Forbindelsen med dette nummer er den, der optager (ingen nyere har taget optagelsen).</summary>
    public bool IsCurrent(int attachment)
    {
        lock (_lock)
        {
            return attachment == _attachment;
        }
    }

    /// <summary>Forbindelsen faldt eller lukkede. Optagelsen kører videre, til den tages op igen eller stoppes.</summary>
    public void Detach(DateTime now)
    {
        lock (_lock)
        {
            Connections = Math.Max(0, Connections - 1);
            LastActivityAt = now;
        }
    }

    /// <summary>Stopper optagelsen: den sidste ytring gives videre, og filen afsluttes og lukkes.</summary>
    public MeetingAudioSegment? Finish()
    {
        lock (_lock)
        {
            if (_finished)
            {
                return null;
            }

            _finished = true;
            var last = segmenter.Flush();
            writer.Finish();
            return last;
        }
    }

    public void Dispose()
    {
        lock (_lock)
        {
            _finished = true;
            writer.Dispose();
            segmenter.Dispose();
        }
    }
}
