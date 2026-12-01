using System.Diagnostics;
using SherpaOnnx;

namespace api.Services.SherpaAsr;

/// <summary>
/// En talegenkendelsesmodel, der er indlæst i hukommelsen (sherpa-onnx' OfflineRecognizer på processoren). Den afkoder ét stykke lyd ad gangen,
/// fordi modellen ikke skal bruges af flere kald samtidig. Sproget er fast fra indlæsningen (Whisper), så der ikke kan komme fransk eller tysk.
/// </summary>
public sealed class SherpaAsrModel : IDisposable
{
    private readonly OfflineRecognizer _recognizer;
    private readonly SemaphoreSlim _gate = new(1, 1);

    private SherpaAsrModel(string name, SherpaAsrKind kind, long sizeBytes, double loadSeconds, OfflineRecognizer recognizer)
    {
        Name = name;
        Kind = kind;
        SizeBytes = sizeBytes;
        LoadSeconds = loadSeconds;
        _recognizer = recognizer;
    }

    public string Name { get; }

    public SherpaAsrKind Kind { get; }

    public long SizeBytes { get; }

    /// <summary>Hvor lang tid indlæsningen tog (3-8 s i spiket).</summary>
    public double LoadSeconds { get; }

    public static SherpaAsrModel Load(string name, string folder, string language, int threads)
    {
        var files = SherpaAsrFiles.Detect(folder) ?? throw new InvalidOperationException($"Modellen {name} mangler filer.");
        var config = new OfflineRecognizerConfig { DecodingMethod = "greedy_search" };
        config.ModelConfig.NumThreads = threads;
        config.ModelConfig.Debug = 0;
        config.ModelConfig.Provider = "cpu";
        switch (files.Kind)
        {
            case SherpaAsrKind.Whisper:
                config.ModelConfig.Whisper.Encoder = files.Encoder;
                config.ModelConfig.Whisper.Decoder = files.Decoder;
                config.ModelConfig.Whisper.Language = language;
                config.ModelConfig.Whisper.Task = "transcribe";
                config.ModelConfig.Whisper.TailPaddings = -1;
                config.ModelConfig.Tokens = files.Tokens;
                break;
            case SherpaAsrKind.Transducer:
                config.ModelConfig.Transducer.Encoder = files.Encoder;
                config.ModelConfig.Transducer.Decoder = files.Decoder;
                config.ModelConfig.Transducer.Joiner = files.Joiner;
                config.ModelConfig.ModelType = "nemo_transducer";
                config.ModelConfig.Tokens = files.Tokens;
                break;
            case SherpaAsrKind.Qwen3:
                config.ModelConfig.Qwen3Asr.ConvFrontend = files.ConvFrontend;
                config.ModelConfig.Qwen3Asr.Encoder = files.Encoder;
                config.ModelConfig.Qwen3Asr.Decoder = files.Decoder;
                config.ModelConfig.Qwen3Asr.Tokenizer = files.TokenizerFolder;
                break;
            case SherpaAsrKind.Ctc:
                config.ModelConfig.Omnilingual.Model = files.Model;
                config.ModelConfig.Tokens = files.Tokens;
                break;
        }

        var size = Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Sum(x => new FileInfo(x).Length);
        var stopwatch = Stopwatch.StartNew();
        var recognizer = new OfflineRecognizer(config);
        return new SherpaAsrModel(name, files.Kind, size, stopwatch.Elapsed.TotalSeconds, recognizer);
    }

    /// <summary>Teksten i lyden (PCM som samples i [-1, 1] i 16 kHz). Kan kun annulleres, før afkodningen begynder.</summary>
    public async Task<string> TranscribeAsync(float[] samples, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        var work = Task.Run(() =>
        {
            try
            {
                return Decode(samples);
            }
            finally
            {
                // Først når afkodningen er færdig, også hvis kalderen er stoppet, så modellen aldrig bruges af to kald.
                _gate.Release();
            }
        }, CancellationToken.None);
        return await work.WaitAsync(cancellationToken);
    }

    private string Decode(float[] samples)
    {
        using var stream = _recognizer.CreateStream();
        stream.AcceptWaveform(16000, samples);
        _recognizer.Decode(stream);
        return stream.Result.Text?.Trim() ?? string.Empty;
    }

    public void Dispose()
    {
        _gate.Wait();
        try
        {
            _recognizer.Dispose();
        }
        finally
        {
            _gate.Release();
        }
    }
}
