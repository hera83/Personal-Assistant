namespace api.Infrastructure.Meetings;

/// <summary>
/// Deler mødets lyd (PCM16 mono i 16 kHz) i ytringer, mens lyden kommer. Under mødet (MeetingRecording) og i Transskribér igen
/// (MeetingReportManager) laver MeetingSegmenters opdeleren, så de to veje altid bruger den samme. En opdeler har tilstand og bruges
/// af én tråd ad gangen (MeetingRecording låser). Tidspunkterne er i forhold til al lyden, opdeleren har fået.
/// </summary>
public interface IMeetingSegmenter : IDisposable
{
    /// <summary>Længden af al lyden, opdeleren har fået (ms).</summary>
    long ProcessedMs { get; }

    /// <summary>Lyd fra mikrofonen i stykker af vilkårlig længde. Giver de ytringer, der er slut.</summary>
    List<MeetingAudioSegment> Add(ReadOnlySpan<byte> pcm16);

    /// <summary>Den ytring, der er i gang (fx når optagelsen holder pause eller stopper), eller null.</summary>
    MeetingAudioSegment? Flush();
}
