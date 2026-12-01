using System.Text.Json;
using asr.Audio;
using asr.Text;
using SherpaOnnx;

namespace asr;

/// <summary>
/// Sprogvalget: FLEURS-klip med sproget låst til dansk og med autodetektion (tomt sprog). Med --lid spørges Whisper også direkte,
/// hvilket sprog den hører (SpokenLanguageIdentification), på klippene og på støjklippene.
/// Kør: lang &lt;model&gt; [--clips 5] [--lid]
/// </summary>
public static class LangTest
{
    public static void Run(Args args)
    {
        var model = args.Positional.FirstOrDefault() ?? throw new ArgumentException("Angiv en Whisper-model.");
        var count = args.Int("clips", 5);
        var clips = Clips.Load("fleurs", count);
        var stamp = Log.Stamp();
        var summary = new Dictionary<string, object?> { ["model"] = model };

        using var csv = new CsvFile(Path.Combine(Paths.Results, $"asr-lang-{model}-{stamp}.csv"),
            "model", "clip", "seconds", "language", "decodeS", "wer", "detected", "text");

        var detected = args.Flag("lid") ? DetectLanguages(model, clips) : new Dictionary<string, string>();

        foreach (var language in new[] { "da", "" })
        {
            using var engine = new Engine(model, language, args.Int("threads", 2));
            int errors = 0, words = 0;
            foreach (var clip in clips)
            {
                var (text, seconds) = engine.Transcribe(Wav.Read(clip.Path));
                var wer = WordErrorRate.Compute(clip.Reference, text);
                errors += wer.Errors;
                words += wer.ReferenceWords;
                csv.Row(model, clip.Id, clip.Seconds, language.Length == 0 ? "auto" : language, seconds, wer.Wer,
                    detected.GetValueOrDefault(clip.Id, string.Empty), text);
                Log.Line($"{model} '{(language.Length == 0 ? "auto" : language)}' {clip.Id}: WER {wer.Wer:P0} \"{text}\"");
            }

            summary[language.Length == 0 ? "auto" : language] = new Dictionary<string, object?> { ["wer"] = Math.Round((double)errors / words, 4), ["errors"] = errors, ["words"] = words };
        }

        summary["detected"] = detected;
        File.WriteAllText(Path.Combine(Paths.Results, $"asr-lang-{model}-{stamp}.json"), JsonSerializer.Serialize(summary, Log.Json));
    }

    /// <summary>Hvilket sprog Whisper hører i klippene og i støjklippene.</summary>
    private static Dictionary<string, string> DetectLanguages(string model, List<Clip> clips)
    {
        var files = Engine.WhisperFiles(model);
        var config = new SpokenLanguageIdentificationConfig();
        config.Whisper.Encoder = files.Encoder;
        config.Whisper.Decoder = files.Decoder;
        config.NumThreads = 2;
        using var identifier = new SpokenLanguageIdentification(config);

        string Detect(float[] samples)
        {
            using var stream = identifier.CreateStream();
            stream.AcceptWaveform(Wav.SampleRate, samples);
            return identifier.Compute(stream).Lang;
        }

        var result = new Dictionary<string, string>();
        foreach (var clip in clips)
        {
            result[clip.Id] = Detect(Wav.Read(clip.Path));
            Log.Line($"{model} sprogidentifikation {clip.Id}: {result[clip.Id]}");
        }

        foreach (var noise in NoiseTest.Generate())
        {
            result["støj " + noise.Id] = Detect(noise.Samples);
            Log.Line($"{model} sprogidentifikation {noise.Id}: {result["støj " + noise.Id]}");
        }

        return result;
    }
}
