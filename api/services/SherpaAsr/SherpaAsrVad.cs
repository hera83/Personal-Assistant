using SherpaOnnx;

namespace api.Services.SherpaAsr;

/// <summary>
/// Silero VAD før talegenkendelsen (step 28): stilhed og støj bliver ikke til tekst, fordi en model, der skal skrive noget, ellers finder på det.
/// Lyden deles i stykker på højst 28 s (Whisper tager højst 30 s), og stykkerne slås sammen, så der er så få som muligt, fordi Whisper
/// bruger et fast vindue og hvert stykke koster lige meget. Indstillingerne er dem, spiket (spikes/asr) målte med.
/// </summary>
public sealed class SherpaAsrVad : IDisposable
{
    public const int SampleRate = 16000;
    public const int Window = 512;
    public const float Threshold = 0.5f;
    public const float MinSilenceSeconds = 0.5f;
    public const float MinSpeechSeconds = 0.25f;
    public const float MaxSpeechSeconds = 28f;

    /// <summary>
    /// VAD'en klipper starten og slutningen af ordene, så den oprindelige lyd tages med før og efter hvert stykke. Spiket målte large-v3 lidt
    /// dårligere med 0,2 s og anbefalede 0,3-0,5 s.
    /// </summary>
    public const double PadSeconds = 0.4;

    private readonly VoiceActivityDetector _detector;
    private readonly Lock _lock = new();

    public SherpaAsrVad(string modelPath)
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

    /// <summary>Stykkerne med tale, med lyden fra før og efter. Tom, når der ingen tale er (støj, stilhed eller ekko af et klik).</summary>
    public List<float[]> Chunks(float[] samples)
    {
        var raw = new List<(int Start, int End)>();
        lock (_lock)
        {
            _detector.Reset();
            for (var offset = 0; offset < samples.Length; offset += Window)
            {
                var window = new float[Window];
                Array.Copy(samples, offset, window, 0, Math.Min(Window, samples.Length - offset));
                _detector.AcceptWaveform(window);
            }

            _detector.Flush();
            while (!_detector.IsEmpty())
            {
                var segment = _detector.Front();
                raw.Add((segment.Start, segment.Start + segment.Samples.Length));
                _detector.Pop();
            }
        }

        return Merge(samples, raw);
    }

    /// <summary>Stykkerne med lidt lyd omkring, slået sammen til stykker på højst MaxSpeechSeconds, med pauserne imellem.</summary>
    public static List<float[]> Merge(float[] samples, List<(int Start, int End)> segments)
    {
        var pad = (int)(PadSeconds * SampleRate);
        var max = (int)(MaxSpeechSeconds * SampleRate);
        var padded = new List<(int Start, int End)>();
        for (var i = 0; i < segments.Count; i++)
        {
            // Pausen mellem to stykker deles, så den samme lyd aldrig kommer med i begge.
            var lowest = i == 0 ? 0 : (segments[i - 1].End + segments[i].Start) / 2;
            var highest = i == segments.Count - 1 ? samples.Length : (segments[i].End + segments[i + 1].Start) / 2;
            padded.Add((Math.Max(lowest, segments[i].Start - pad), Math.Min(highest, segments[i].End + pad)));
        }

        var chunks = new List<float[]>();
        var index = 0;
        while (index < padded.Count)
        {
            var start = padded[index].Start;
            var end = padded[index].End;
            index++;
            while (index < padded.Count && padded[index].End - start <= max)
            {
                end = padded[index].End;
                index++;
            }

            var chunk = new float[Math.Max(0, end - start)];
            Array.Copy(samples, start, chunk, 0, chunk.Length);
            chunks.Add(chunk);
        }

        return chunks;
    }

    /// <summary>Uden VAD: lyden i stykker på højst MaxSpeechSeconds.</summary>
    public static List<float[]> Fixed(float[] samples)
    {
        var max = (int)(MaxSpeechSeconds * SampleRate);
        var chunks = new List<float[]>();
        for (var offset = 0; offset < samples.Length; offset += max)
        {
            chunks.Add(samples.AsSpan(offset, Math.Min(max, samples.Length - offset)).ToArray());
        }

        return chunks;
    }

    public void Dispose() => _detector.Dispose();
}
