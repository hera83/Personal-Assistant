using System.Diagnostics;
using api.Services.SherpaAsr;
using SherpaOnnx;

namespace optagelse;

/// <summary>
/// En indlæst talegenkender (Whisper eller Parakeet) fra asr-spikets modeller, og den samme vej som api's SherpaAsrService: Silero VAD deler
/// lyden i stykker, hvert stykke afkodes, og teksten renses for løkker og tekstning (SherpaAsrText).
/// </summary>
public sealed class Engine : IDisposable
{
    private readonly OfflineRecognizer recognizer;
    private readonly SherpaAsrVad vad = new(Paths.SileroVad);

    public string Name { get; }

    public Engine(string name, int threads)
    {
        Name = name;
        var dir = Path.Combine(Paths.Models, name);
        if (!Directory.Exists(dir)) throw new DirectoryNotFoundException($"Modellen {name} er ikke hentet ({dir}).");

        var config = new OfflineRecognizerConfig { DecodingMethod = "greedy_search" };
        config.ModelConfig.NumThreads = threads;
        config.ModelConfig.Debug = 0;
        config.ModelConfig.Provider = "cpu";
        if (name.Contains("whisper", StringComparison.OrdinalIgnoreCase))
        {
            config.ModelConfig.Whisper.Encoder = FindModelFile(dir, "*-encoder");
            config.ModelConfig.Whisper.Decoder = FindModelFile(dir, "*-decoder");
            config.ModelConfig.Tokens = Find(dir, "*-tokens.txt");
            config.ModelConfig.Whisper.Language = "da";
            config.ModelConfig.Whisper.Task = "transcribe";
            config.ModelConfig.Whisper.TailPaddings = -1;
        }
        else if (name.Contains("parakeet", StringComparison.OrdinalIgnoreCase))
        {
            config.ModelConfig.Transducer.Encoder = FindModelFile(dir, "encoder");
            config.ModelConfig.Transducer.Decoder = FindModelFile(dir, "decoder");
            config.ModelConfig.Transducer.Joiner = FindModelFile(dir, "joiner");
            config.ModelConfig.Tokens = Find(dir, "tokens.txt");
            config.ModelConfig.ModelType = "nemo_transducer";
        }
        else
        {
            throw new NotSupportedException($"Ukendt modeltype for {name}.");
        }

        recognizer = new OfflineRecognizer(config);
    }

    /// <summary>Én ytring: VAD, afkodning af hvert stykke og rensning. Giver teksten og tiden.</summary>
    public (string Text, double Seconds) Transcribe(float[] samples)
    {
        var watch = Stopwatch.StartNew();
        var parts = new List<string>();
        foreach (var chunk in vad.Chunks(samples))
        {
            if (SherpaAsrText.Clean(Decode(chunk)) is { Length: > 0 } text) parts.Add(text);
        }

        return (string.Join(' ', parts), watch.Elapsed.TotalSeconds);
    }

    private string Decode(float[] samples)
    {
        using var stream = recognizer.CreateStream();
        stream.AcceptWaveform(16000, samples);
        recognizer.Decode(stream);
        return (stream.Result.Text ?? string.Empty).Trim();
    }

    private static string Find(string dir, string pattern)
    {
        var files = Directory.GetFiles(dir, pattern, SearchOption.AllDirectories)
            .Where(x => !x.Contains("test_wavs", StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x.Length)
            .ToArray();
        return files.Length > 0 ? files[0] : throw new FileNotFoundException($"{pattern} findes ikke i {dir}.");
    }

    /// <summary>Foretrækker int8, ellers float32.</summary>
    private static string FindModelFile(string dir, string stem)
    {
        var int8 = Directory.GetFiles(dir, $"{stem}.int8.onnx", SearchOption.AllDirectories).OrderBy(x => x.Length).FirstOrDefault();
        return int8 ?? Find(dir, $"{stem}.onnx");
    }

    public void Dispose()
    {
        recognizer.Dispose();
        vad.Dispose();
    }
}
