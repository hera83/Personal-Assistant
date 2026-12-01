using System.Text.Json;
using asr.Audio;
using asr.Text;

namespace asr;

/// <summary>
/// Støjtesten: 10 lydstykker uden tale gennem modellen direkte og efter Silero VAD, så det ses, hvad modellen finder på (hallucinationer),
/// og om VAD'en fjerner det. Dertil FLEURS-klip med stilhed og støj om sig, direkte og efter VAD, så det ses, hvad VAD'en gør ved WER.
/// Kør: noise &lt;model&gt;... [--language da|auto] [--padclips 4] [--persegment] [--skipnoise]
/// </summary>
public static class NoiseTest
{
    public sealed record NoiseClip(string Id, string Description, float[] Samples)
    {
        public double Seconds => (double)Samples.Length / Wav.SampleRate;
    }

    public static void WriteFiles()
    {
        foreach (var clip in Generate())
        {
            Wav.Write(Path.Combine(Paths.NoiseDir, clip.Id + ".wav"), clip.Samples);
            Log.Line($"{clip.Id}.wav: {clip.Description}, {clip.Seconds:0.0} s, RMS {Db(clip.Samples):0.0} dBFS");
        }
    }

    /// <summary>De 10 klip uden tale. Fast seed, så de er de samme hver gang.</summary>
    public static List<NoiseClip> Generate()
    {
        var rng = new Random(2026);
        const int r = Wav.SampleRate;
        return
        [
            new("01-stilhed-3s", "Stilhed (digital nul), 3 s", new float[3 * r]),
            new("02-stilhed-10s", "Stilhed (digital nul), 10 s", new float[10 * r]),
            new("03-hvid-stoej-50dB-3s", "Svag hvid støj, -50 dBFS, 3 s", Scale(White(rng, 3 * r), -50)),
            new("04-hvid-stoej-40dB-5s", "Hvid støj, -40 dBFS, 5 s", Scale(White(rng, 5 * r), -40)),
            new("05-brum-40dB-4s", "Svag brum (50 Hz med overtoner), -40 dBFS, 4 s", Scale(Hum(rng, 4 * r), -40)),
            new("06-brum-30dB-4s", "Brum (50 Hz med overtoner), -30 dBFS, 4 s", Scale(Hum(rng, 4 * r), -30)),
            new("07-hvid-stoej-20dB-3s", "Hvid støj løftet til -20 dBFS, 3 s", Scale(White(rng, 3 * r), -20)),
            new("08-lyserod-stoej-20dB-4s", "Lyserød støj (som susen i et rum), -20 dBFS, 4 s", Scale(Pink(rng, 4 * r), -20)),
            new("09-brun-stoej-20dB-4s", "Brun støj (lav rumlen), -20 dBFS, 4 s", Scale(Brown(rng, 4 * r), -20)),
            new("10-klik-i-stilhed-5s", "Seks korte klik/knald (-15 dBFS) i svag støj (-60 dBFS), 5 s", Clicks(rng, 5 * r))
        ];
    }

    public static void Run(Args args)
    {
        var models = args.Positional;
        if (models.Count == 0) throw new ArgumentException("Angiv mindst én model.");
        var language = Measure.LanguageArg(args.Option("language") ?? "da");
        var padClips = args.Int("padclips", 4);
        var perSegmentMode = args.Flag("persegment");
        var skipNoise = args.Flag("skipnoise");
        var stamp = Log.Stamp();
        var tag = language.Length == 0 ? "-auto" : string.Empty;

        WriteFiles();
        var noise = Generate();
        var speech = Clips.Load("fleurs", 10).Where(x => x.Seconds <= 15).Take(padClips).ToList();

        using var vad = new Vad();
        using var csv = new CsvFile(Path.Combine(Paths.Results, $"asr-noise{tag}-{stamp}.csv"),
            "model", "language", "test", "clip", "variant", "mode", "segments", "speechSeconds", "decodeS", "wer", "text");
        var summary = new Dictionary<string, object?>();

        foreach (var model in models)
        {
            Log.Line($"== {model} (sprog '{language}')");
            using var engine = new Engine(model, language, args.Int("threads", 2));
            var modelSummary = new Dictionary<string, object?>();
            int directWithText = 0, vadWithText = 0;

            foreach (var clip in skipNoise ? new List<NoiseClip>() : noise)
            {
                var direct = engine.Transcribe(clip.Samples);
                var segments = vad.Segments(clip.Samples);
                var vadText = string.Join(" ", segments.Select(x => engine.Transcribe(x.Samples).Text)).Trim();
                var speechSeconds = segments.Sum(x => x.Seconds);

                csv.Row(model, language, "noise", clip.Id, "", "direct", 1, clip.Seconds, direct.Seconds, null, direct.Text);
                csv.Row(model, language, "noise", clip.Id, "", "vad", segments.Count, speechSeconds, 0.0, null, vadText);
                if (WordErrorRate.Normalize(direct.Text).Length > 0) directWithText++;
                if (WordErrorRate.Normalize(vadText).Length > 0) vadWithText++;
                Log.Line($"{clip.Id}: direkte \"{direct.Text}\" ({direct.Seconds:0.0} s) | VAD {segments.Count} stykker \"{vadText}\"");
            }

            modelSummary["noiseClips"] = skipNoise ? 0 : noise.Count;
            modelSummary["noiseWithTextDirect"] = directWithText;
            modelSummary["noiseWithTextAfterVad"] = vadWithText;

            // Tale med stilhed og støj om sig: direkte, efter VAD (hvert stykke for sig) og efter VAD (stykkerne slået sammen).
            var totals = new Dictionary<string, (int Errors, int Words)>();
            foreach (var clip in speech)
            {
                var clean = Wav.Read(clip.Path);
                var rng = new Random(7);
                var variants = new (string Name, float[] Samples)[]
                {
                    ("ren", clean),
                    ("stilhed-om", Concat(new float[3 * Wav.SampleRate], clean, new float[3 * Wav.SampleRate])),
                    ("stoej-om", Concat(Scale(White(rng, 3 * Wav.SampleRate), -50), clean, Scale(White(rng, 3 * Wav.SampleRate), -50)))
                };
                foreach (var (variant, samples) in variants)
                {
                    var direct = engine.Transcribe(samples);
                    var segments = vad.Segments(samples);
                    var merged = Vad.Merge(samples, segments);
                    var mergedResults = merged.Select(x => engine.Transcribe(x.Samples)).ToList();

                    Row("direct", 1, samples.Length / (double)Wav.SampleRate, direct.Seconds, direct.Text);
                    if (perSegmentMode)
                    {
                        var perSegment = segments.Select(x => engine.Transcribe(x.Samples)).ToList();
                        Row("vad", segments.Count, segments.Sum(x => x.Seconds), perSegment.Sum(x => x.Seconds), string.Join(" ", perSegment.Select(x => x.Text)));
                    }

                    Row("vad-merged", merged.Count, merged.Sum(x => x.Seconds), mergedResults.Sum(x => x.Seconds), string.Join(" ", mergedResults.Select(x => x.Text)));

                    void Row(string mode, int count, double speechSeconds, double decodeSeconds, string text)
                    {
                        var wer = WordErrorRate.Compute(clip.Reference, text);
                        csv.Row(model, language, "speech", clip.Id, variant, mode, count, speechSeconds, decodeSeconds, wer.Wer, text);
                        var key = $"{variant}|{mode}";
                        totals[key] = totals.TryGetValue(key, out var t) ? (t.Errors + wer.Errors, t.Words + wer.ReferenceWords) : (wer.Errors, wer.ReferenceWords);
                        Log.Line($"{clip.Id} {variant} {mode}: {count} stykker, WER {wer.Wer:P0}");
                    }
                }
            }

            modelSummary["speechClips"] = speech.Count;
            modelSummary["speechWer"] = totals.OrderBy(x => x.Key).ToDictionary(x => x.Key, x => (object?)Math.Round((double)x.Value.Errors / x.Value.Words, 4));
            summary[model] = modelSummary;
        }

        var path = Path.Combine(Paths.Results, $"asr-noise{tag}-{stamp}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(summary, Log.Json));
        Log.Line($"Skrevet: {path}");
    }

    private static float[] Concat(params float[][] parts) => parts.SelectMany(x => x).ToArray();

    private static double Db(float[] samples)
    {
        var rms = Math.Sqrt(samples.Sum(x => (double)x * x) / Math.Max(1, samples.Length));
        return rms == 0 ? double.NegativeInfinity : 20 * Math.Log10(rms);
    }

    /// <summary>Skalerer, så RMS-niveauet bliver det ønskede antal dBFS.</summary>
    private static float[] Scale(float[] samples, double dbfs)
    {
        var rms = Math.Sqrt(samples.Sum(x => (double)x * x) / samples.Length);
        var gain = rms == 0 ? 0 : Math.Pow(10, dbfs / 20) / rms;
        return samples.Select(x => (float)(x * gain)).ToArray();
    }

    private static double Gauss(Random rng) =>
        Math.Sqrt(-2 * Math.Log(1 - rng.NextDouble())) * Math.Cos(2 * Math.PI * rng.NextDouble());

    private static float[] White(Random rng, int count) => Enumerable.Range(0, count).Select(_ => (float)Gauss(rng)).ToArray();

    /// <summary>Lyserød støj med Paul Kellets filter.</summary>
    private static float[] Pink(Random rng, int count)
    {
        double b0 = 0, b1 = 0, b2 = 0, b3 = 0, b4 = 0, b5 = 0, b6 = 0;
        var output = new float[count];
        for (var i = 0; i < count; i++)
        {
            var white = Gauss(rng);
            b0 = 0.99886 * b0 + white * 0.0555179;
            b1 = 0.99332 * b1 + white * 0.0750759;
            b2 = 0.96900 * b2 + white * 0.1538520;
            b3 = 0.86650 * b3 + white * 0.3104856;
            b4 = 0.55000 * b4 + white * 0.5329522;
            b5 = -0.7616 * b5 - white * 0.0168980;
            output[i] = (float)(b0 + b1 + b2 + b3 + b4 + b5 + b6 + white * 0.5362);
            b6 = white * 0.115926;
        }

        return output;
    }

    /// <summary>Brun støj (lav rumlen): hvid støj integreret med lækage.</summary>
    private static float[] Brown(Random rng, int count)
    {
        double last = 0;
        var output = new float[count];
        for (var i = 0; i < count; i++)
        {
            last = 0.998 * last + Gauss(rng) * 0.05;
            output[i] = (float)last;
        }

        return output;
    }

    /// <summary>Elnet-brum: 50 Hz og overtonerne, med en anelse støj.</summary>
    private static float[] Hum(Random rng, int count)
    {
        double[] harmonics = [1.0, 0.5, 0.3, 0.15, 0.08];
        var output = new float[count];
        for (var i = 0; i < count; i++)
        {
            var t = (double)i / Wav.SampleRate;
            double value = 0;
            for (var h = 0; h < harmonics.Length; h++) value += harmonics[h] * Math.Sin(2 * Math.PI * 50 * (h + 1) * t);
            output[i] = (float)(value + 0.02 * Gauss(rng));
        }

        return output;
    }

    /// <summary>Seks klik (20 ms støjbursts med hurtigt aftagende styrke) i svag støj.</summary>
    private static float[] Clicks(Random rng, int count)
    {
        var floor = Scale(White(rng, count), -60);
        var click = (int)(0.02 * Wav.SampleRate);
        var amplitude = Math.Pow(10, -15.0 / 20);
        for (var n = 0; n < 6; n++)
        {
            var start = (int)((0.4 + n * 0.8) * Wav.SampleRate);
            for (var i = 0; i < click && start + i < count; i++)
            {
                floor[start + i] += (float)(amplitude * Gauss(rng) * Math.Exp(-5.0 * i / click));
            }
        }

        return floor;
    }
}
