using api.Infrastructure.Meetings;
using SherpaOnnx;

namespace optagelse;

/// <summary>
/// Opdeling af mødets lyd i ytringer, som den bruges i step 32: lyden kommer i rammer (som fra websocket'en), og færdige ytringer gives tilbage
/// med det samme. Alle kandidater har samme grænseflade, så de kan måles side om side. MeetingSegmenter er grundlinjen (A0).
/// </summary>
public interface ISegmenter : IDisposable
{
    string Name { get; }

    /// <summary>Længden af al lyden, opdeleren har fået (ms).</summary>
    long ProcessedMs { get; }

    List<MeetingAudioSegment> Add(ReadOnlySpan<byte> pcm16);

    List<MeetingAudioSegment> Flush();
}

/// <summary>A0: den rigtige MeetingSegmenter fra api (kildefil), som den er i dag.</summary>
public sealed class BaselineSegmenter : ISegmenter
{
    private readonly MeetingSegmenter inner = new();

    public string Name => "baseline";

    public long ProcessedMs => inner.ProcessedMs;

    public List<MeetingAudioSegment> Add(ReadOnlySpan<byte> pcm16) => inner.Add(pcm16);

    public List<MeetingAudioSegment> Flush() => inner.Flush() is { } last ? [last] : [];

    public void Dispose()
    {
    }
}

/// <summary>Den rigtige SileroMeetingSegmenter fra api (kildefil, step 33), så målingen kan kontrollere, at den giver det samme som kandidaten ovenfor.</summary>
public sealed class ProductionSegmenter : ISegmenter
{
    private readonly SileroMeetingSegmenter inner = new(Paths.SileroVad);

    public string Name => "api-silero";

    public long ProcessedMs => inner.ProcessedMs;

    public List<MeetingAudioSegment> Add(ReadOnlySpan<byte> pcm16) => inner.Add(pcm16);

    public List<MeetingAudioSegment> Flush() => inner.Flush() is { } last ? [last] : [];

    public void Dispose() => inner.Dispose();
}

public enum FloorMode
{
    /// <summary>Fraktilen af rammernes niveau i et vindue (som MeetingSegmenter).</summary>
    Percentile,

    /// <summary>Minimum af det udjævnede niveau (200 ms) i et vindue ("minimum statistics"): følger støjen, også når der tales næsten hele tiden.</summary>
    MinStat
}

public sealed record EnergyOptions(
    string Name,
    FloorMode Floor = FloorMode.Percentile,
    double Fraction = 0.10,
    int WindowSeconds = 10,
    double MaxFloorDbfs = -35,
    double BiasDb = 0,
    double StartDb = 12,
    double StayDb = 12,
    double MinThresholdDbfs = -50,
    int EndSilenceMs = 700,
    int PreRollMs = 200,
    int MinSpeechMs = 300,
    int MaxSegmentMs = 30_000,
    int SmoothFrames = 10,
    bool BandPass = false,
    int VoteWindow = 1,
    int VoteNeeded = 1);

/// <summary>
/// En kopi af MeetingSegmenter med de dele, step 32 prøver at ændre, som valg: hvordan gulvet findes (fraktil eller minimum), hvor højt over
/// gulvet en ytring starter, og hvor højt den skal blive for at fortsætte (hysterese). Med standardværdierne er den identisk med grundlinjen
/// (kontrolleres i målingen).
/// </summary>
public sealed class EnergySegmenter : ISegmenter
{
    public const int SampleRate = 16000;
    public const int FrameMs = 20;
    private const int FrameSamples = SampleRate * FrameMs / 1000;
    private const int FrameBytes = FrameSamples * 2;
    private const int FloorUpdateFrames = 25;
    private const double AbsoluteMinFloorDbfs = -75;

    private readonly EnergyOptions _o;
    private readonly int _windowFrames;
    private readonly byte[] _partial = new byte[FrameBytes];
    private int _partialBytes;
    private long _frames;

    private readonly double[] _levels;
    private int _levelCount;
    private readonly double[] _energies;
    private double _energySum;
    private double _floor = -60;

    private readonly Queue<byte[]> _preRoll = new();
    private MemoryStream? _segment;
    private long _segmentStartFrame;
    private int _speechFrames;
    private int _silenceFrames;

    private readonly Biquad[] _band;
    private readonly Queue<bool> _votes = new();
    private int _voteCount;

    public EnergySegmenter(EnergyOptions options)
    {
        _o = options;
        // Talebåndet: højpas 300 Hz og lavpas 3400 Hz (2. orden). Lyserød støj og brum ligger mest under 300 Hz, så signal/støj bliver bedre.
        _band = options.BandPass ? [Biquad.HighPass(300), Biquad.LowPass(3400)] : [];
        _windowFrames = options.WindowSeconds * 1000 / FrameMs;
        _levels = new double[_windowFrames];
        _energies = new double[Math.Max(1, options.SmoothFrames)];
    }

    public string Name => _o.Name;

    public long ProcessedMs => _frames * FrameMs;

    /// <summary>Det aktuelle støjgulv (dBFS), til diagnosen.</summary>
    public double CurrentFloor => _floor;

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

    public List<MeetingAudioSegment> Flush()
    {
        var segment = _segment is null ? null : Complete(_silenceFrames);
        _segment = null;
        _preRoll.Clear();
        return segment is null ? [] : [segment];
    }

    private void ProcessFrame(List<MeetingAudioSegment> result)
    {
        var (level, energy) = Level(_partial, _band);
        var index = (int)(_frames % _windowFrames);
        if (_o.Floor == FloorMode.Percentile)
        {
            _levels[index] = level;
            _levelCount = Math.Min(_levelCount + 1, _windowFrames);
        }
        else
        {
            var slot = (int)(_frames % _energies.Length);
            _energySum += energy - _energies[slot];
            _energies[slot] = energy;
            if (_frames + 1 >= _energies.Length)
            {
                var mean = Math.Max(_energySum / _energies.Length, 1e-20);
                _levels[index] = 10 * Math.Log10(mean);
                _levelCount = Math.Min(_levelCount + 1, _windowFrames);
            }
        }

        if (_frames % FloorUpdateFrames == 0 && _levelCount > 0)
        {
            var estimate = _o.Floor == FloorMode.Percentile ? Percentile(_o.Fraction) : _levels.AsSpan(0, _levelCount).ToArray().Min() + _o.BiasDb;
            _floor = Math.Clamp(estimate, AbsoluteMinFloorDbfs, _o.MaxFloorDbfs);
        }

        var frameIndex = _frames++;
        var frame = _partial.ToArray();

        if (_segment is null)
        {
            var above = level > Math.Max(_floor + _o.StartDb, _o.MinThresholdDbfs);
            _votes.Enqueue(above);
            _voteCount += above ? 1 : 0;
            while (_votes.Count > _o.VoteWindow)
            {
                _voteCount -= _votes.Dequeue() ? 1 : 0;
            }

            if (_voteCount < _o.VoteNeeded || !above)
            {
                _preRoll.Enqueue(frame);
                while (_preRoll.Count > Math.Max(_o.PreRollMs / FrameMs, _o.VoteWindow))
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
            _votes.Clear();
            _voteCount = 0;
            _segment.Write(frame);
            _speechFrames = Math.Max(1, _o.VoteNeeded);
            _silenceFrames = 0;
            return;
        }

        var loud = level > Math.Max(_floor + _o.StayDb, _o.MinThresholdDbfs);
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

        if (_silenceFrames * FrameMs >= _o.EndSilenceMs)
        {
            if (Complete(_silenceFrames) is { } done)
            {
                result.Add(done);
            }

            _segment = null;
        }
        else if ((_frames - _segmentStartFrame) * FrameMs >= _o.MaxSegmentMs)
        {
            if (Complete(0) is { } done)
            {
                result.Add(done);
            }

            _segment = new MemoryStream();
            _segmentStartFrame = _frames;
            _speechFrames = 0;
            _silenceFrames = 0;
        }
    }

    private MeetingAudioSegment? Complete(int trailingSilenceFrames)
    {
        var keepSilenceFrames = Math.Min(trailingSilenceFrames, 200 / FrameMs);
        var bytes = _segment!.ToArray();
        var length = bytes.Length - (trailingSilenceFrames - keepSilenceFrames) * FrameBytes;
        if (_speechFrames * FrameMs < _o.MinSpeechMs || length <= 0)
        {
            return null;
        }

        var startMs = _segmentStartFrame * FrameMs;
        return new MeetingAudioSegment(startMs, startMs + length / FrameBytes * FrameMs, bytes[..length]);
    }

    private double Percentile(double fraction)
    {
        var sorted = _levels.AsSpan(0, _levelCount).ToArray();
        Array.Sort(sorted);
        return sorted[(int)Math.Min(sorted.Length - 1, Math.Floor(sorted.Length * fraction))];
    }

    /// <summary>Niveauet i dBFS (RMS, -100 for stilhed) og energien (middelkvadrat) af en ramme, evt. efter et filter (talebåndet).</summary>
    private static (double Level, double Energy) Level(byte[] frame, Biquad[] filters)
    {
        double sum = 0;
        for (var i = 0; i < frame.Length; i += 2)
        {
            double sample = (short)(frame[i] | (frame[i + 1] << 8));
            foreach (var filter in filters)
            {
                sample = filter.Process(sample);
            }

            sum += sample * sample;
        }

        var rms = Math.Sqrt(sum / (frame.Length / 2));
        var energy = sum / (frame.Length / 2) / (32768.0 * 32768.0);
        return (rms < 1 ? -100 : 20 * Math.Log10(rms / 32768), energy);
    }

    public void Dispose()
    {
    }
}

/// <summary>Et 2. ordens filter (Butterworth), der holder sin tilstand fra ramme til ramme.</summary>
public sealed class Biquad
{
    private readonly double _b0, _b1, _b2, _a1, _a2;
    private double _x1, _x2, _y1, _y2;

    private Biquad(double b0, double b1, double b2, double a1, double a2)
    {
        _b0 = b0;
        _b1 = b1;
        _b2 = b2;
        _a1 = a1;
        _a2 = a2;
    }

    public static Biquad LowPass(double frequency) => Create(frequency, high: false);

    public static Biquad HighPass(double frequency) => Create(frequency, high: true);

    private static Biquad Create(double frequency, bool high)
    {
        var omega = 2 * Math.PI * frequency / 16000;
        var alpha = Math.Sin(omega) / (2 * Math.Sqrt(0.5));
        var cos = Math.Cos(omega);
        var a0 = 1 + alpha;
        return high
            ? new Biquad((1 + cos) / 2 / a0, -(1 + cos) / a0, (1 + cos) / 2 / a0, -2 * cos / a0, (1 - alpha) / a0)
            : new Biquad((1 - cos) / 2 / a0, (1 - cos) / a0, (1 - cos) / 2 / a0, -2 * cos / a0, (1 - alpha) / a0);
    }

    public double Process(double x)
    {
        var y = _b0 * x + _b1 * _x1 + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
        _x2 = _x1;
        _x1 = x;
        _y2 = _y1;
        _y1 = y;
        return y;
    }
}

public sealed record SileroOptions(
    string Name,
    float Threshold = 0.5f,
    float MinSilenceSeconds = 0.5f,
    float MinSpeechSeconds = 0.25f,
    float MaxSpeechSeconds = 28f,
    double PadBeforeSeconds = 0.3,
    double PadAfterSeconds = 0.3,
    bool AutoGain = false,
    double GainTargetPeakDbfs = -12,
    double GainMaxDb = 30,
    double GainReleaseDbPerWindow = 0.1,
    int GainWindowSeconds = 5);

/// <summary>
/// B: Silero VAD (sherpa-onnx, som SherpaAsrVad i api) på lyden, mens den kommer. Detektoren giver tale-stykker, når der har været pause i
/// MinSilenceSeconds, og stykkerne får lidt af den oprindelige lyd før og efter (Silero klipper ordenes start og slutning).
/// </summary>
public sealed class SileroSegmenter : ISegmenter
{
    public const int SampleRate = 16000;
    private const int Window = 512;

    private readonly SileroOptions _o;
    private readonly VoiceActivityDetector _detector;
    private short[] _audio = new short[SampleRate * 60];
    private int _count;
    private int _fed;
    private long _lastEnd;

    // Automatisk forstærkning af det, detektoren hører (ikke af den lyd, der gemmes): svag tale langt fra mikrofonen er ellers for lav til Silero.
    private readonly double[] _recent;
    private int _recentCount;
    private double _gainDb;

    public SileroSegmenter(SileroOptions options)
    {
        _o = options;
        _recent = new double[Math.Max(1, options.GainWindowSeconds * SampleRate / Window)];
        var config = new VadModelConfig();
        config.SileroVad.Model = Paths.SileroVad;
        config.SileroVad.Threshold = options.Threshold;
        config.SileroVad.MinSilenceDuration = options.MinSilenceSeconds;
        config.SileroVad.MinSpeechDuration = options.MinSpeechSeconds;
        config.SileroVad.MaxSpeechDuration = options.MaxSpeechSeconds;
        config.SileroVad.WindowSize = Window;
        config.SampleRate = SampleRate;
        config.NumThreads = 1;
        config.Debug = 0;
        _detector = new VoiceActivityDetector(config, 60);
    }

    public string Name => _o.Name;

    public long ProcessedMs => (long)_count * 1000 / SampleRate;

    public List<MeetingAudioSegment> Add(ReadOnlySpan<byte> pcm16)
    {
        var samples = pcm16.Length / 2;
        if (_count + samples > _audio.Length)
        {
            Array.Resize(ref _audio, Math.Max(_audio.Length * 2, _count + samples));
        }

        for (var i = 0; i < samples; i++)
        {
            _audio[_count + i] = (short)(pcm16[i * 2] | (pcm16[i * 2 + 1] << 8));
        }

        _count += samples;
        var window = new float[Window];
        while (_count - _fed >= Window)
        {
            double sum = 0;
            for (var i = 0; i < Window; i++)
            {
                window[i] = _audio[_fed + i] / 32768f;
                sum += (double)window[i] * window[i];
            }

            if (_o.AutoGain)
            {
                var gain = (float)Math.Pow(10, NextGainDb(Math.Sqrt(sum / Window)) / 20);
                for (var i = 0; i < Window; i++)
                {
                    window[i] = Math.Clamp(window[i] * gain, -1f, 1f);
                }
            }

            _detector.AcceptWaveform(window);
            _fed += Window;
        }

        var result = new List<MeetingAudioSegment>();
        Drain(result);
        return result;
    }

    /// <summary>Forstærkningen (dB) til det næste vindue: hurtigt ned, når lyden bliver højere, og op igen med GainReleaseDbPerWindow pr. vindue på 32 ms (0,1 = 3 dB i sekundet).</summary>
    private double NextGainDb(double rms)
    {
        var level = rms < 1e-6 ? -100 : 20 * Math.Log10(rms);
        _recent[_recentCount++ % _recent.Length] = level;
        var recentMax = _recent.Take(Math.Min(_recentCount, _recent.Length)).Max();
        var target = Math.Clamp(_o.GainTargetPeakDbfs - recentMax, 0, _o.GainMaxDb);
        _gainDb = target < _gainDb ? target : Math.Min(target, _gainDb + _o.GainReleaseDbPerWindow);
        return Math.Clamp(Math.Min(_gainDb, -6 - level), 0, _o.GainMaxDb);
    }

    public List<MeetingAudioSegment> Flush()
    {
        var result = new List<MeetingAudioSegment>();
        _detector.Flush();
        Drain(result);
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
            var from = (int)Math.Max(_lastEnd, start - (long)(_o.PadBeforeSeconds * SampleRate));
            var to = (int)Math.Min(_count, end + (long)(_o.PadAfterSeconds * SampleRate));
            if (to <= from)
            {
                continue;
            }

            var bytes = new byte[(to - from) * 2];
            Buffer.BlockCopy(_audio, from * 2, bytes, 0, bytes.Length);
            result.Add(new MeetingAudioSegment((long)from * 1000 / SampleRate, (long)to * 1000 / SampleRate, bytes));
            _lastEnd = to;
        }
    }

    public void Dispose() => _detector.Dispose();
}

/// <summary>
/// C: Silero afgør, hvor der er tale, og et energigulv (minimum af det udjævnede niveau over 20 s) fjerner stykker, hvor lyden ikke ligger
/// tydeligt over støjen. Så en jævn susen eller et klap, som Silero tager for tale, ikke bliver en ytring.
/// </summary>
public sealed class HybridSegmenter : ISegmenter
{
    private readonly SileroSegmenter _silero;
    private readonly EnergySegmenter _energy;
    private readonly string _name;
    private readonly double _vetoDb;
    private readonly double _minLoudFraction;

    public HybridSegmenter(string name, SileroOptions silero, double vetoDb = 6, double minLoudFraction = 0.25)
    {
        _name = name;
        _silero = new SileroSegmenter(silero);
        // Bruges kun til at følge gulvet. Dens egne ytringer smides væk.
        _energy = new EnergySegmenter(new EnergyOptions("gulv", FloorMode.MinStat, WindowSeconds: 20, MaxFloorDbfs: -30, BiasDb: 2));
        _vetoDb = vetoDb;
        _minLoudFraction = minLoudFraction;
    }

    public string Name => _name;

    public long ProcessedMs => _silero.ProcessedMs;

    public List<MeetingAudioSegment> Add(ReadOnlySpan<byte> pcm16)
    {
        _energy.Add(pcm16);
        return Filter(_silero.Add(pcm16));
    }

    public List<MeetingAudioSegment> Flush()
    {
        _energy.Flush();
        return Filter(_silero.Flush());
    }

    private List<MeetingAudioSegment> Filter(List<MeetingAudioSegment> segments)
    {
        var threshold = _energy.CurrentFloor + _vetoDb;
        return segments.Where(x => LoudFraction(x.Pcm16, threshold) >= _minLoudFraction).ToList();
    }

    private static double LoudFraction(byte[] pcm, double thresholdDbfs)
    {
        const int frameBytes = 640;
        var loud = 0;
        var total = 0;
        for (var offset = 0; offset + frameBytes <= pcm.Length; offset += frameBytes)
        {
            double sum = 0;
            for (var i = offset; i < offset + frameBytes; i += 2)
            {
                var sample = (short)(pcm[i] | (pcm[i + 1] << 8));
                sum += (double)sample * sample;
            }

            var rms = Math.Sqrt(sum / (frameBytes / 2));
            var level = rms < 1 ? -100 : 20 * Math.Log10(rms / 32768);
            if (level > thresholdDbfs && level > -58)
            {
                loud++;
            }

            total++;
        }

        return total == 0 ? 0 : (double)loud / total;
    }

    public void Dispose() => _silero.Dispose();
}

/// <summary>Kandidaterne ved navn. Navnet er det samme i rapporten.</summary>
public static class Candidates
{
    public static ISegmenter Create(string name) => name switch
    {
        "baseline" => new BaselineSegmenter(),
        "api-silero" => new ProductionSegmenter(),
        _ when All.TryGetValue(name, out var factory) => factory(),
        _ => throw new ArgumentException($"Ukendt kandidat {name}. Brug 'list' for at se dem.")
    };

    private static readonly Dictionary<string, Func<ISegmenter>> All = Build();

    public static IEnumerable<string> Names => ["baseline", "api-silero", .. All.Keys];

    private static Dictionary<string, Func<ISegmenter>> Build()
    {
        var all = new Dictionary<string, Func<ISegmenter>>();

        // A0 som energi-kandidat: skal give det samme som baseline (kontrol af, at kopien er rigtig).
        Add(new EnergyOptions("e-kopi"));

        // A1-A3: gulv, tærskel, hysterese, pause og mindsteniveau.
        var floors = new (string Tag, FloorMode Mode, double Fraction, int Window, double Bias)[]
        {
            ("P10w10", FloorMode.Percentile, 0.10, 10, 0),
            ("P5w20", FloorMode.Percentile, 0.05, 20, 0),
            ("P2w30", FloorMode.Percentile, 0.02, 30, 0),
            ("M10", FloorMode.MinStat, 0, 10, 2),
            ("M20", FloorMode.MinStat, 0, 20, 2),
            ("M30", FloorMode.MinStat, 0, 30, 2)
        };
        var thresholds = new (string Tag, double Start, double Stay)[] { ("12-12", 12, 12), ("10-6", 10, 6), ("8-8", 8, 8), ("8-4", 8, 4) };
        foreach (var floor in floors)
        {
            foreach (var threshold in thresholds)
            {
                foreach (var minDb in new[] { -50.0, -58.0 })
                {
                    foreach (var end in new[] { 700, 500 })
                    {
                        Add(new EnergyOptions($"e-{floor.Tag}-t{threshold.Tag}-m{-minDb:0}-p{end}", floor.Mode, floor.Fraction, floor.Window,
                            BiasDb: floor.Bias, StartDb: threshold.Start, StayDb: threshold.Stay, MinThresholdDbfs: minDb, EndSilenceMs: end));
                    }
                }
            }
        }

        // A4: efter diagnosen (stille klip forsvinder, fordi marginen er 12 dB): lavere margin, afstemning over flere rammer og talebåndet.
        var shapes = new (string Tag, double Start, double Stay, int Window, int Needed)[]
        {
            ("12-12-v1", 12, 12, 1, 1), ("9-6-v1", 9, 6, 1, 1), ("8-4-v6", 8, 4, 10, 6), ("6-3-v7", 6, 3, 10, 7), ("6-4-v6", 6, 4, 10, 6), ("5-3-v8", 5, 3, 10, 8)
        };
        foreach (var floor in floors.Where(x => x.Tag is "P10w10" or "P5w20" or "M20"))
        {
            foreach (var shape in shapes)
            {
                foreach (var band in new[] { false, true })
                {
                    foreach (var minDb in new[] { -50.0, -58.0 })
                    {
                        Add(new EnergyOptions($"e2-{floor.Tag}-t{shape.Tag}{(band ? "-bp" : string.Empty)}-m{-minDb:0}", floor.Mode, floor.Fraction, floor.Window,
                            BiasDb: floor.Bias, StartDb: shape.Start, StayDb: shape.Stay, MinThresholdDbfs: minDb, BandPass: band,
                            VoteWindow: shape.Window, VoteNeeded: shape.Needed));
                    }
                }
            }
        }

        // B: Silero i strømning.
        foreach (var threshold in new[] { 0.5f, 0.35f, 0.3f, 0.25f })
        {
            foreach (var silence in new[] { 0.3f, 0.5f, 0.7f })
            {
                foreach (var gain in new[] { false, true })
                {
                    var options = new SileroOptions($"s-t{threshold:0.00}-p{silence:0.0}{(gain ? "-ag" : string.Empty)}", threshold, silence, AutoGain: gain);
                    all[options.Name] = () => new SileroSegmenter(options);
                }
            }
        }

        // B2: efter den første udeholdte måling (en meget stille taler lige efter en høj gik tabt, fordi forstærkningen slap for langsomt):
        // hurtigere frigivelse og kortere hukommelse for det højeste niveau.
        foreach (var (tag, release, window) in new[] { ("agm", 0.3, 3), ("agf", 0.6, 2), ("agx", 1.0, 1) })
        {
            foreach (var threshold in new[] { 0.35f, 0.5f })
            {
                var options = new SileroOptions($"s-t{threshold:0.00}-p0.5-{tag}", threshold, 0.5f, AutoGain: true, GainReleaseDbPerWindow: release, GainWindowSeconds: window);
                all[options.Name] = () => new SileroSegmenter(options);
            }
        }

        // B3: efter den anden udeholdte måling (sætninger blev delt ved vejrtrækningspauser i det rene rum: 26-28 ytringer mod 20 i facit): pausen på 0,7 s som i dag.
        foreach (var threshold in new[] { 0.35f, 0.3f })
        {
            var options = new SileroOptions($"s-t{threshold:0.00}-p0.7-agm", threshold, 0.7f, AutoGain: true, GainReleaseDbPerWindow: 0.3, GainWindowSeconds: 3);
            all[options.Name] = () => new SileroSegmenter(options);
        }

        // C: Silero med energi-udvalg.
        foreach (var threshold in new[] { 0.5f, 0.35f })
        {
            foreach (var gain in new[] { false, true })
            {
                var options = new SileroOptions($"h-t{threshold:0.00}-p0.5{(gain ? "-ag" : string.Empty)}", threshold, 0.5f, AutoGain: gain);
                all[options.Name] = () => new HybridSegmenter(options.Name, options);
            }
        }

        return all;

        void Add(EnergyOptions options) => all[options.Name] = () => new EnergySegmenter(options);
    }
}
