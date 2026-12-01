using System.Diagnostics;
using SherpaOnnx;

namespace asr;

/// <summary>En indlæst model. Navnet er mappen under .data/models/.</summary>
public sealed class Engine : IDisposable
{
    private readonly OfflineRecognizer recognizer;

    public string Name { get; }
    public string Dir { get; }
    public string Kind { get; }
    public string Language { get; }
    public int Threads { get; }
    public double LoadSeconds { get; }
    public long SizeBytes { get; }

    public Engine(string name, string language, int threads)
    {
        Name = name;
        Dir = Path.Combine(Paths.Models, name);
        if (!Directory.Exists(Dir)) throw new DirectoryNotFoundException($"Modellen {name} er ikke hentet ({Dir}).");

        Kind = KindOf(name);
        Language = language;
        Threads = threads;
        SizeBytes = Directory.GetFiles(Dir, "*", SearchOption.AllDirectories).Sum(x => new FileInfo(x).Length);

        var config = BuildConfig();
        var sw = Stopwatch.StartNew();
        recognizer = new OfflineRecognizer(config);
        LoadSeconds = sw.Elapsed.TotalSeconds;
    }

    public static string KindOf(string name) =>
        name.Contains("whisper", StringComparison.OrdinalIgnoreCase) ? "whisper" :
        name.Contains("parakeet", StringComparison.OrdinalIgnoreCase) ? "transducer" :
        name.Contains("qwen3", StringComparison.OrdinalIgnoreCase) ? "qwen3" :
        name.Contains("omnilingual", StringComparison.OrdinalIgnoreCase) ? "omnilingual" :
        throw new NotSupportedException($"Ukendt modeltype for {name}.");

    public (string Text, double Seconds) Transcribe(float[] samples)
    {
        var sw = Stopwatch.StartNew();
        using var stream = recognizer.CreateStream();
        stream.AcceptWaveform(Audio.Wav.SampleRate, samples);
        recognizer.Decode(stream);
        var text = stream.Result.Text ?? string.Empty;
        return (text.Trim(), sw.Elapsed.TotalSeconds);
    }

    private string Find(string pattern, bool required = true) => Find(Dir, pattern, required);

    private static string Find(string dir, string pattern, bool required = true)
    {
        var files = Directory.GetFiles(dir, pattern, SearchOption.AllDirectories)
            .Where(x => !x.Contains("test_wavs", StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x.Length)
            .ToArray();
        if (files.Length == 0)
        {
            return required ? throw new FileNotFoundException($"{pattern} findes ikke i {dir}.") : string.Empty;
        }

        return files[0];
    }

    /// <summary>Whisper-filerne (int8 foretrækkes), også til sprogidentifikationen.</summary>
    public static (string Encoder, string Decoder, string Tokens) WhisperFiles(string modelName)
    {
        var dir = Path.Combine(Paths.Models, modelName);
        var encoder = Find(dir, "*-encoder.int8.onnx", required: false) is { Length: > 0 } e ? e : Find(dir, "*-encoder.onnx");
        var decoder = Find(dir, "*-decoder.int8.onnx", required: false) is { Length: > 0 } d ? d : Find(dir, "*-decoder.onnx");
        return (encoder, decoder, Find(dir, "*-tokens.txt"));
    }

    /// <summary>Foretrækker int8, ellers float32.</summary>
    private string FindModelFile(string stem)
    {
        var int8 = Find($"{stem}.int8.onnx", required: false);
        return int8.Length > 0 ? int8 : Find($"{stem}.onnx");
    }

    private OfflineRecognizerConfig BuildConfig()
    {
        var config = new OfflineRecognizerConfig();
        config.ModelConfig.NumThreads = Threads;
        config.ModelConfig.Debug = 0;
        config.ModelConfig.Provider = "cpu";
        config.DecodingMethod = "greedy_search";

        switch (Kind)
        {
            case "whisper":
                var files = WhisperFiles(Name);
                config.ModelConfig.Whisper.Encoder = files.Encoder;
                config.ModelConfig.Whisper.Decoder = files.Decoder;
                config.ModelConfig.Tokens = files.Tokens;
                config.ModelConfig.Whisper.Language = Language;
                config.ModelConfig.Whisper.Task = "transcribe";
                config.ModelConfig.Whisper.TailPaddings = -1;
                break;
            case "transducer":
                config.ModelConfig.Transducer.Encoder = FindModelFile("encoder");
                config.ModelConfig.Transducer.Decoder = FindModelFile("decoder");
                config.ModelConfig.Transducer.Joiner = FindModelFile("joiner");
                config.ModelConfig.Tokens = Find("tokens.txt");
                config.ModelConfig.ModelType = "nemo_transducer";
                break;
            case "qwen3":
                config.ModelConfig.Qwen3Asr.ConvFrontend = FindModelFile("conv_frontend");
                config.ModelConfig.Qwen3Asr.Encoder = FindModelFile("encoder");
                config.ModelConfig.Qwen3Asr.Decoder = FindModelFile("decoder");
                config.ModelConfig.Qwen3Asr.Tokenizer = Path.GetDirectoryName(Find("tokenizer_config.json"))!;
                break;
            case "omnilingual":
                config.ModelConfig.Omnilingual.Model = FindModelFile("model");
                config.ModelConfig.Tokens = Find("tokens.txt");
                break;
        }

        return config;
    }

    public void Dispose() => recognizer.Dispose();
}
