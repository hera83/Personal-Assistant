namespace api.Services.SherpaAsr;

/// <summary>Modeltyperne, den indbyggede talegenkendelse kan indlæse fra sherpa-onnx' udgivelse asr-models.</summary>
public enum SherpaAsrKind
{
    /// <summary>OpenAI Whisper: encoder, decoder og tokens. Et fast vindue på 30 s, så hvert stykke koster lige meget.</summary>
    Whisper,

    /// <summary>NeMo transducer (Parakeet): encoder, decoder, joiner og tokens.</summary>
    Transducer,

    /// <summary>Qwen3-ASR: conv_frontend, encoder, decoder og en mappe med tokenizeren.</summary>
    Qwen3,

    /// <summary>Omnilingual ASR (CTC): én model og tokens.</summary>
    Ctc
}

/// <summary>
/// Filerne i en udpakket model (ren hjælper): typen findes ud fra, hvilke filer der er, og int8-filerne foretrækkes, når begge findes.
/// En model er hentet, når filerne passer til en af typerne.
/// </summary>
public sealed record SherpaAsrFiles(
    SherpaAsrKind Kind,
    string Tokens,
    string Encoder,
    string Decoder,
    string Joiner,
    string Model,
    string ConvFrontend,
    string TokenizerFolder,
    bool Int8)
{
    public static SherpaAsrFiles? Detect(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return null;
        }

        var convFrontend = Find(folder, "conv_frontend");
        if (convFrontend.Length > 0)
        {
            var encoder = Find(folder, "encoder");
            var decoder = Find(folder, "decoder");
            var tokenizer = Directory.GetFiles(folder, "tokenizer_config.json", SearchOption.AllDirectories).FirstOrDefault();
            return encoder.Length > 0 && decoder.Length > 0 && tokenizer is not null
                ? new SherpaAsrFiles(SherpaAsrKind.Qwen3, string.Empty, encoder, decoder, string.Empty, string.Empty, convFrontend,
                    Path.GetDirectoryName(tokenizer)!, IsInt8(encoder))
                : null;
        }

        var joiner = Find(folder, "joiner");
        var tokens = FindFile(folder, "tokens.txt");
        if (joiner.Length > 0)
        {
            var encoder = Find(folder, "encoder");
            var decoder = Find(folder, "decoder");
            return encoder.Length > 0 && decoder.Length > 0 && tokens.Length > 0
                ? new SherpaAsrFiles(SherpaAsrKind.Transducer, tokens, encoder, decoder, joiner, string.Empty, string.Empty, string.Empty, IsInt8(encoder))
                : null;
        }

        var whisperEncoder = FindWhisper(folder, "encoder");
        var whisperDecoder = FindWhisper(folder, "decoder");
        var whisperTokens = FindFile(folder, "*-tokens.txt");
        if (whisperEncoder.Length > 0 && whisperDecoder.Length > 0 && whisperTokens.Length > 0)
        {
            return new SherpaAsrFiles(SherpaAsrKind.Whisper, whisperTokens, whisperEncoder, whisperDecoder, string.Empty, string.Empty, string.Empty,
                string.Empty, IsInt8(whisperEncoder));
        }

        var model = Find(folder, "model");
        return model.Length > 0 && tokens.Length > 0
            ? new SherpaAsrFiles(SherpaAsrKind.Ctc, tokens, string.Empty, string.Empty, string.Empty, model, string.Empty, string.Empty, IsInt8(model))
            : null;
    }

    public static bool IsComplete(string folder) => Detect(folder) is not null;

    private static bool IsInt8(string file) => file.Contains(".int8.", StringComparison.OrdinalIgnoreCase);

    /// <summary>"stem.int8.onnx" hvis den findes, ellers "stem.onnx".</summary>
    private static string Find(string folder, string stem) =>
        FindFile(folder, $"{stem}.int8.onnx") is { Length: > 0 } int8 ? int8 : FindFile(folder, $"{stem}.onnx");

    /// <summary>Whisper-filerne hedder fx "small-encoder.int8.onnx".</summary>
    private static string FindWhisper(string folder, string part) =>
        FindFile(folder, $"*-{part}.int8.onnx") is { Length: > 0 } int8 ? int8 : FindFile(folder, $"*-{part}.onnx");

    private static string FindFile(string folder, string pattern) =>
        Directory.GetFiles(folder, pattern, SearchOption.AllDirectories)
            .Where(x => !x.Contains("test_wavs", StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x.Length)
            .FirstOrDefault() ?? string.Empty;
}
