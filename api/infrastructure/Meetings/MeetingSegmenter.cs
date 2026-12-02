namespace api.Infrastructure.Meetings;

/// <summary>
/// Deler mødets lyd (PCM16 mono i 16 kHz) i ytringer til tale ind ud fra lydniveauet. Ren hjælper uden I/O.
/// Støjgulvet er det niveau, 10 % af lyden de seneste 10 sekunder ligger under (højst MaxFloorDbfs), så rummets baggrund følges, og tale,
/// der fylder det meste af tiden, ikke bliver til gulv. En ytring starter over gulvet + ThresholdDb (mindst MinThresholdDbfs) med lyden fra
/// PreRollMs før, slutter efter EndSilenceMs under tærsklen og skæres efter MaxSegmentMs (tale ind tager ca. 60 s, spiket).
/// Ytringer med mindre end MinSpeechMs tale glemmes. Tidspunkterne er i forhold til al lyden, segmenteren har fået.
/// Det er tilbagefaldet (step 33): SileroMeetingSegmenter bruges, når Silero VAD er hentet (MeetingSegmenters). Step 32 målte, at ingen opdeling
/// efter lydniveau alene var robust nok til at afløse den: den finder kun 48 % af talen ved 20 dB signal/støj, fordi en ytring først starter
/// 12 dB over gulvet, og klip under ca. 5 dB signal/støj derfor aldrig findes.
/// </summary>
public sealed class MeetingSegmenter : IMeetingSegmenter
{
    public const int SampleRate = 16000;
    public const int FrameMs = 20;
    private const int FrameSamples = SampleRate * FrameMs / 1000;
    private const int FrameBytes = FrameSamples * 2;
    private const int FloorWindowFrames = 10_000 / FrameMs;
    private const int FloorUpdateFrames = 25;

    public int EndSilenceMs { get; init; } = 700;
    public int MaxSegmentMs { get; init; } = 30_000;
    public int MinSpeechMs { get; init; } = 300;
    public int PreRollMs { get; init; } = 200;
    public double ThresholdDb { get; init; } = 12;
    public double MinThresholdDbfs { get; init; } = -50;

    /// <summary>
    /// Gulvet kommer aldrig over dette niveau. Ellers bliver tale, der fylder næsten hele vinduet (fx fra første øjeblik eller et langt
    /// oplæg), til gulv, og resten af talen går tabt. Baggrundsstøj som et fjernsyn i rummet ligger normalt under.
    /// </summary>
    public double MaxFloorDbfs { get; init; } = -35;

    private readonly byte[] _partial = new byte[FrameBytes];
    private int _partialBytes;
    private long _frames;

    private readonly double[] _levels = new double[FloorWindowFrames];
    private int _levelCount;
    private double _floor = -60;

    private readonly Queue<byte[]> _preRoll = new();
    private MemoryStream? _segment;
    private long _segmentStartFrame;
    private int _speechFrames;
    private int _silenceFrames;

    /// <summary>Længden af al lyden, segmenteren har fået (ms).</summary>
    public long ProcessedMs => _frames * FrameMs;

    public List<MeetingAudioSegment> Add(ReadOnlySpan<byte> pcm16)
    {
        var result = new List<MeetingAudioSegment>();
        while (pcm16.Length > 0)
        {
            var take = Math.Min(pcm16.Length, FrameBytes - _partialBytes);
            pcm16[..take].CopyTo(_partial.AsSpan(_partialBytes));
            _partialBytes += take;
            pcm16 = pcm16[take..];
            if (_partialBytes == FrameBytes)
            {
                ProcessFrame(result);
                _partialBytes = 0;
            }
        }

        return result;
    }

    /// <summary>Den ytring, der er i gang (fx når optagelsen holder pause eller stopper), eller null.</summary>
    public MeetingAudioSegment? Flush()
    {
        var segment = _segment is null ? null : Complete(trailingSilenceFrames: _silenceFrames);
        _segment = null;
        _preRoll.Clear();
        return segment;
    }

    private void ProcessFrame(List<MeetingAudioSegment> result)
    {
        var level = Level(_partial);
        _levels[(int)(_frames % FloorWindowFrames)] = level;
        _levelCount = Math.Min(_levelCount + 1, FloorWindowFrames);
        if (_frames % FloorUpdateFrames == 0)
        {
            _floor = Math.Min(Percentile(0.10), MaxFloorDbfs);
        }

        var loud = level > Math.Max(_floor + ThresholdDb, MinThresholdDbfs);
        var frame = _partial.ToArray();
        var frameIndex = _frames++;

        if (_segment is null)
        {
            if (!loud)
            {
                _preRoll.Enqueue(frame);
                while (_preRoll.Count > PreRollMs / FrameMs)
                {
                    _preRoll.Dequeue();
                }

                return;
            }

            _segment = new MemoryStream();
            _segmentStartFrame = frameIndex - _preRoll.Count;
            foreach (var earlier in _preRoll)
            {
                _segment.Write(earlier);
            }

            _preRoll.Clear();
            _segment.Write(frame);
            _speechFrames = 1;
            _silenceFrames = 0;
            return;
        }

        _segment.Write(frame);
        if (loud)
        {
            _speechFrames++;
            _silenceFrames = 0;
        }
        else
        {
            _silenceFrames++;
        }

        if (_silenceFrames * FrameMs >= EndSilenceMs)
        {
            Emit(result, Complete(_silenceFrames));
            _segment = null;
        }
        else if ((_frames - _segmentStartFrame) * FrameMs >= MaxSegmentMs)
        {
            // Tale uden pause: ytringen skæres, og talen fortsætter i en ny ytring lige efter.
            Emit(result, Complete(trailingSilenceFrames: 0));
            _segment = new MemoryStream();
            _segmentStartFrame = _frames;
            _speechFrames = 0;
            _silenceFrames = 0;
        }
    }

    /// <summary>Ytringen uden stilheden til sidst ud over 200 ms, eller null, når den har for lidt tale.</summary>
    private MeetingAudioSegment? Complete(int trailingSilenceFrames)
    {
        var keepSilenceFrames = Math.Min(trailingSilenceFrames, 200 / FrameMs);
        var bytes = _segment!.ToArray();
        var length = bytes.Length - (trailingSilenceFrames - keepSilenceFrames) * FrameBytes;
        if (_speechFrames * FrameMs < MinSpeechMs || length <= 0)
        {
            return null;
        }

        var startMs = _segmentStartFrame * FrameMs;
        return new MeetingAudioSegment(startMs, startMs + length / FrameBytes * FrameMs, bytes[..length]);
    }

    private static void Emit(List<MeetingAudioSegment> result, MeetingAudioSegment? segment)
    {
        if (segment is not null)
        {
            result.Add(segment);
        }
    }

    private double Percentile(double fraction)
    {
        var sorted = _levels.AsSpan(0, _levelCount).ToArray();
        Array.Sort(sorted);
        return sorted[(int)Math.Min(sorted.Length - 1, Math.Floor(sorted.Length * fraction))];
    }

    /// <summary>Lydniveauet i dBFS (RMS). Stilhed er -100.</summary>
    private static double Level(byte[] frame)
    {
        double sum = 0;
        for (var i = 0; i < frame.Length; i += 2)
        {
            var sample = (short)(frame[i] | (frame[i + 1] << 8));
            sum += (double)sample * sample;
        }

        var rms = Math.Sqrt(sum / (frame.Length / 2));
        return rms < 1 ? -100 : 20 * Math.Log10(rms / 32768);
    }

    public void Dispose()
    {
    }
}
