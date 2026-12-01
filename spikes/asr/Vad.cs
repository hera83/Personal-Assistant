using SherpaOnnx;

namespace asr;

/// <summary>
/// Silero VAD før talegenkendelsen: klipper stilhed og støj væk og giver kun de stykker, hvor der er tale.
/// Indstillingerne er dem, step 28 foreslås at bruge (mere om dem i RAPPORT.md).
/// </summary>
public sealed class Vad : IDisposable
{
    public const int Window = 512;
    public const float Threshold = 0.5f;
    public const float MinSilenceSeconds = 0.5f;
    public const float MinSpeechSeconds = 0.25f;

    /// <summary>Whisper tager højst 30 s. Længere tale deles af VAD'en.</summary>
    public const float MaxSpeechSeconds = 28f;

    private readonly VoiceActivityDetector detector;

    public Vad()
    {
        var config = new VadModelConfig();
        config.SileroVad.Model = Paths.SileroVad;
        config.SileroVad.Threshold = Threshold;
        config.SileroVad.MinSilenceDuration = MinSilenceSeconds;
        config.SileroVad.MinSpeechDuration = MinSpeechSeconds;
        config.SileroVad.MaxSpeechDuration = MaxSpeechSeconds;
        config.SileroVad.WindowSize = Window;
        config.SampleRate = Audio.Wav.SampleRate;
        config.NumThreads = 1;
        config.Debug = 0;
        detector = new VoiceActivityDetector(config, 60);
    }

    public sealed record Segment(int Start, float[] Samples)
    {
        public double StartSeconds => (double)Start / Audio.Wav.SampleRate;
        public double Seconds => (double)Samples.Length / Audio.Wav.SampleRate;
    }

    /// <summary>
    /// Finder talestykkerne. <paramref name="padSeconds"/> tager lidt af den oprindelige lyd med før og efter hvert stykke,
    /// fordi VAD'en ellers klipper starten og slutningen af ordene.
    /// </summary>
    public List<Segment> Segments(float[] samples, double padSeconds = 0.2)
    {
        detector.Reset();
        for (var offset = 0; offset < samples.Length; offset += Window)
        {
            var count = Math.Min(Window, samples.Length - offset);
            var window = new float[Window];
            Array.Copy(samples, offset, window, 0, count);
            detector.AcceptWaveform(window);
        }

        detector.Flush();

        var raw = new List<(int Start, int End)>();
        while (!detector.IsEmpty())
        {
            var segment = detector.Front();
            raw.Add((segment.Start, segment.Start + segment.Samples.Length));
            detector.Pop();
        }

        // Pausen mellem to stykker deles, så den samme lyd aldrig kommer med i begge.
        var result = new List<Segment>();
        var pad = (int)(padSeconds * Audio.Wav.SampleRate);
        for (var i = 0; i < raw.Count; i++)
        {
            var lowest = i == 0 ? 0 : (raw[i - 1].End + raw[i].Start) / 2;
            var highest = i == raw.Count - 1 ? samples.Length : (raw[i].End + raw[i + 1].Start) / 2;
            var start = Math.Max(lowest, raw[i].Start - pad);
            var end = Math.Min(highest, raw[i].End + pad);
            var padded = new float[Math.Max(0, end - start)];
            Array.Copy(samples, start, padded, 0, padded.Length);
            result.Add(new Segment(start, padded));
        }

        return result;
    }

    /// <summary>
    /// Slår stykker sammen til så få bidder som muligt (højst <see cref="MaxSpeechSeconds"/>), med pauserne imellem.
    /// Whisper bruger altid et fast 30 s-vindue, så hvert stykke koster lige meget uanset længde. Færre bidder er hurtigere.
    /// </summary>
    public static List<Segment> Merge(float[] samples, List<Segment> segments)
    {
        var chunks = new List<Segment>();
        var max = (int)(MaxSpeechSeconds * Audio.Wav.SampleRate);
        var i = 0;
        while (i < segments.Count)
        {
            var start = segments[i].Start;
            var end = segments[i].Start + segments[i].Samples.Length;
            i++;
            while (i < segments.Count && segments[i].Start + segments[i].Samples.Length - start <= max)
            {
                end = segments[i].Start + segments[i].Samples.Length;
                i++;
            }

            var chunk = new float[end - start];
            Array.Copy(samples, start, chunk, 0, chunk.Length);
            chunks.Add(new Segment(start, chunk));
        }

        return chunks;
    }

    public void Dispose() => detector.Dispose();
}
