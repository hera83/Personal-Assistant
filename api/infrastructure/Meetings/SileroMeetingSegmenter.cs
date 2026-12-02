using SherpaOnnx;

namespace api.Infrastructure.Meetings;

/// <summary>
/// Deler mødets lyd i ytringer med Silero VAD (sherpa-onnx, den samme model som SherpaAsrVad bruger til tale ind) på lyden, mens den kommer
/// (step 33). Silero hører, om lyden ligner tale, og ikke kun, om den er højere end støjen, så den finder også svag tale i et rum med støj:
/// step 32 målte 82 % af talen mod 48 % hos MeetingSegmenter ved 20 dB signal/støj, og Whisper turbos ordfejl i støj faldt fra 66,0 % til
/// 48,7 %, det samme som med en perfekt opdeling. En ytring starter, når detektoren hører tale (mindst MinSpeechSeconds), og slutter efter
/// MinSilenceSeconds pause, og den får PadSeconds af den oprindelige lyd før og efter, fordi Silero klipper ordenes start og slutning.
/// Ytringer er højst MaxSpeechSeconds (tale ind tager ca. 60 s).
/// Detektoren hører en forstærket kopi af lyden (automatisk forstærkning, se NextGainDb): svag tale langt fra mikrofonen eller en stille
/// taler efter en høj er ellers for lav til den (step 32). Lyden, der gemmes og skrives ned, er uændret.
/// </summary>
public sealed class SileroMeetingSegmenter : IMeetingSegmenter
{
    public const int SampleRate = MeetingSegmenter.SampleRate;
    public const int Window = 512;
    public const float Threshold = 0.35f;
    public const float MinSilenceSeconds = 0.7f;
    public const float MinSpeechSeconds = 0.25f;
    public const float MaxSpeechSeconds = 28f;
    public const double PadSeconds = 0.3;

    /// <summary>Forstærkningen gør det højeste niveau de seneste GainMemorySeconds til dette (dBFS), men aldrig mere end GainMaxDb.</summary>
    public const double GainTargetPeakDbfs = -12;

    public const double GainMaxDb = 30;

    /// <summary>Efter forstærkningen ligger et vindue aldrig over dette niveau (dBFS): højt tale bliver ikke skåret af.</summary>
    public const double GainCeilingDbfs = -6;

    /// <summary>Forstærkningen går op med så mange dB pr. vindue på 32 ms (0,3 = 9 dB i sekundet) og ned med det samme.</summary>
    public const double GainReleaseDbPerWindow = 0.3;

    public const int GainMemorySeconds = 3;

    /// <summary>Lyden, der kan hentes tilbage til ytringerne (et stykke er højst MaxSpeechSeconds plus luft).</summary>
    private const int KeepSeconds = 90;

    private readonly VoiceActivityDetector _detector;
    private readonly short[] _buffer = new short[KeepSeconds * SampleRate];
    private long _bufferStart;
    private int _bufferCount;
    private long _total;
    private long _fed;
    private long _lastEnd;
    private int _pendingByte = -1;
    private readonly List<MeetingAudioSegment> _carry = [];

    private readonly double[] _recent = new double[GainMemorySeconds * SampleRate / Window];
    private int _recentCount;
    private double _gainDb;

    public SileroMeetingSegmenter(string modelPath)
    {
        var config = new VadModelConfig();
        config.SileroVad.Model = modelPath;
        config.SileroVad.Threshold = Threshold;
        config.SileroVad.MinSilenceDuration = MinSilenceSeconds;
        config.SileroVad.MinSpeechDuration = MinSpeechSeconds;
        config.SileroVad.MaxSpeechDuration = MaxSpeechSeconds;
        config.SileroVad.WindowSize = Window;
        config.SampleRate = SampleRate;
        config.NumThreads = 1;
        config.Debug = 0;
        _detector = new VoiceActivityDetector(config, 60);
    }

    public long ProcessedMs => _total * 1000 / SampleRate;

    public List<MeetingAudioSegment> Add(ReadOnlySpan<byte> pcm16)
    {
        var result = TakeCarried();

        // Lyden tages i stykker på 0,5 s, så bufferen aldrig taber lyd, detektoren endnu ikke har hørt, selv om et kald giver mange minutter.
        const int chunkBytes = SampleRate;
        while (pcm16.Length > 0)
        {
            var take = Math.Min(pcm16.Length, chunkBytes);
            Append(pcm16[..take]);
            pcm16 = pcm16[take..];
            Feed();
            Drain(result);
        }

        return result;
    }

    /// <summary>Giver detektoren de hele vinduer, der er lagt i bufferen (efter den automatiske forstærkning).</summary>
    private void Feed()
    {
        var window = new float[Window];
        while (_total - _fed >= Window)
        {
            var offset = (int)(_fed - _bufferStart);
            double sum = 0;
            for (var i = 0; i < Window; i++)
            {
                window[i] = _buffer[offset + i] / 32768f;
                sum += (double)window[i] * window[i];
            }

            var gain = (float)Math.Pow(10, NextGainDb(Math.Sqrt(sum / Window)) / 20);
            if (gain > 1.0001f)
            {
                for (var i = 0; i < Window; i++)
                {
                    window[i] = Math.Clamp(window[i] * gain, -1f, 1f);
                }
            }

            _detector.AcceptWaveform(window);
            _fed += Window;
        }
    }

    /// <summary>Den ytring, der er i gang. Er der flere (kan ikke ske efter Add), gives resten med det næste kald til Add.</summary>
    public MeetingAudioSegment? Flush()
    {
        _detector.Flush();
        var result = TakeCarried();
        Drain(result);
        if (result.Count == 0)
        {
            return null;
        }

        _carry.AddRange(result.Skip(1));
        return result[0];
    }

    /// <summary>Lyden lægges i en rullende buffer, så ytringerne kan få deres lyd (med luft) og en optagelse på mange timer ikke fylder mere.</summary>
    private void Append(ReadOnlySpan<byte> pcm16)
    {
        if (_pendingByte >= 0 && pcm16.Length > 0)
        {
            Store((short)(_pendingByte | (pcm16[0] << 8)));
            pcm16 = pcm16[1..];
            _pendingByte = -1;
        }

        var samples = pcm16.Length / 2;
        for (var i = 0; i < samples; i++)
        {
            Store((short)(pcm16[i * 2] | (pcm16[i * 2 + 1] << 8)));
        }

        if (pcm16.Length % 2 == 1)
        {
            _pendingByte = pcm16[^1];
        }
    }

    private void Store(short sample)
    {
        if (_bufferCount == _buffer.Length)
        {
            // Den ældste halvdel droppes. Ytringerne er højst 28 s, og detektoren har allerede fået lyden.
            var drop = _buffer.Length / 2;
            Array.Copy(_buffer, drop, _buffer, 0, _bufferCount - drop);
            _bufferCount -= drop;
            _bufferStart += drop;
        }

        _buffer[_bufferCount++] = sample;
        _total++;
    }

    private List<MeetingAudioSegment> TakeCarried()
    {
        var result = new List<MeetingAudioSegment>(_carry);
        _carry.Clear();
        return result;
    }

    private void Drain(List<MeetingAudioSegment> result)
    {
        while (!_detector.IsEmpty())
        {
            var segment = _detector.Front();
            _detector.Pop();
            long start = segment.Start;
            var end = start + segment.Samples.Length;
            var from = Math.Max(Math.Max(_lastEnd, _bufferStart), start - (long)(PadSeconds * SampleRate));
            var to = Math.Min(_total, end + (long)(PadSeconds * SampleRate));
            if (to <= from)
            {
                continue;
            }

            var bytes = new byte[(to - from) * 2];
            Buffer.BlockCopy(_buffer, (int)(from - _bufferStart) * 2, bytes, 0, bytes.Length);
            result.Add(new MeetingAudioSegment(from * 1000 / SampleRate, to * 1000 / SampleRate, bytes));
            _lastEnd = to;
        }
    }

    /// <summary>
    /// Forstærkningen (dB) til det næste vindue: ned med det samme, når lyden bliver højere, og op med GainReleaseDbPerWindow, når den bliver
    /// svagere. Målet er, at det højeste niveau de seneste GainMemorySeconds ligger ved GainTargetPeakDbfs, og forstærkningen er aldrig negativ.
    /// </summary>
    private double NextGainDb(double rms)
    {
        var level = rms < 1e-6 ? -100 : 20 * Math.Log10(rms);
        _recent[_recentCount++ % _recent.Length] = level;
        var recentMax = double.MinValue;
        for (var i = 0; i < Math.Min(_recentCount, _recent.Length); i++)
        {
            recentMax = Math.Max(recentMax, _recent[i]);
        }

        var target = Math.Clamp(GainTargetPeakDbfs - recentMax, 0, GainMaxDb);
        _gainDb = target < _gainDb ? target : Math.Min(target, _gainDb + GainReleaseDbPerWindow);
        return Math.Clamp(Math.Min(_gainDb, GainCeilingDbfs - level), 0, GainMaxDb);
    }

    public void Dispose() => _detector.Dispose();
}
