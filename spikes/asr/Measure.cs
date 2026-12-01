using System.Diagnostics;
using System.Text.Json;
using asr.Audio;
using asr.Text;

namespace asr;

/// <summary>
/// Måler en model: WER på FLEURS og Helle hver for sig (samme WordErrorRate og samme klip som Gemma-baseline), svartid pr. klip,
/// real time factor og indlæsningstid. Kør: measure &lt;model&gt; [--sets fleurs,helle] [--threads 2] [--language da|auto] [--limit n]
/// </summary>
public static class Measure
{
    public static void Run(Args args)
    {
        var name = args.Positional.FirstOrDefault() ?? throw new ArgumentException("Angiv en model (mappenavn under .data/models/).");
        var language = LanguageArg(args.Option("language") ?? "da");
        var threads = args.Int("threads", 2);
        var limit = args.Int("limit", int.MaxValue);
        var sets = (args.Option("sets") ?? "fleurs,helle").Split(',', StringSplitOptions.RemoveEmptyEntries);
        var stamp = Log.Stamp();
        var tag = args.Option("tag") is { Length: > 0 } t ? "-" + t : string.Empty;

        Log.Line($"Indlæser {name} (sprog '{language}', {threads} tråde) ...");
        using var engine = new Engine(name, language, threads);
        var peakAfterLoad = Process.GetCurrentProcess().PeakWorkingSet64 / 1e6;
        Log.Line($"Indlæst på {engine.LoadSeconds:0.0} s, {engine.SizeBytes / 1e6:0} MB på disk, spids-RAM {peakAfterLoad:0} MB.");

        var summary = new Dictionary<string, object?>
        {
            ["model"] = name,
            ["kind"] = engine.Kind,
            ["language"] = language,
            ["threads"] = threads,
            ["sizeBytes"] = engine.SizeBytes,
            ["loadS"] = Math.Round(engine.LoadSeconds, 2),
            ["peakRamMbAfterLoad"] = Math.Round(peakAfterLoad),
            ["measuredAt"] = DateTime.Now.ToString("s")
        };

        using var csv = new CsvFile(Path.Combine(Paths.Results, $"asr-measure-{name}{tag}-{stamp}.csv"),
            "model", "set", "clip", "seconds", "latencyS", "rtf", "wer", "errors", "words", "reference", "hypothesis", "raw");

        var setSummaries = new Dictionary<string, object?>();
        var warmedUp = false;
        foreach (var set in sets)
        {
            var clips = Clips.Load(set, Math.Min(limit, Clips.BaselineCount(set)));
            if (!warmedUp)
            {
                // Første kald i processen er koldt (hukommelse og tråde varmes op). Det måles for sig og tæller ikke med i statistikken.
                var first = Wav.Read(clips[0].Path);
                var cold = engine.Transcribe(first);
                summary["firstCallS"] = Math.Round(cold.Seconds, 2);
                Log.Line($"Første (kolde) kald på {clips[0].Seconds:0.0} s lyd: {cold.Seconds:0.0} s.");
                warmedUp = true;
            }

            int errors = 0, words = 0;
            var latencies = new List<double>();
            var rtfs = new List<double>();
            var clipWers = new List<double>();
            var index = 0;
            foreach (var clip in clips)
            {
                index++;
                var samples = Wav.Read(clip.Path);
                var (text, seconds) = engine.Transcribe(samples);
                var wer = WordErrorRate.Compute(clip.Reference, text);
                errors += wer.Errors;
                words += wer.ReferenceWords;
                latencies.Add(seconds);
                rtfs.Add(seconds / clip.Seconds);
                clipWers.Add(wer.Wer);
                csv.Row(name, set, clip.Id, clip.Seconds, seconds, seconds / clip.Seconds, wer.Wer, wer.Errors, wer.ReferenceWords,
                    wer.ReferenceNormalized, wer.HypothesisNormalized, text);
                Log.Line($"{name} {set} {index}/{clips.Count} {clip.Id}: {clip.Seconds:0.0} s lyd, {seconds:0.0} s, WER {wer.Wer:P0}");
            }

            var audioSeconds = clips.Sum(x => x.Seconds);
            setSummaries[set] = new Dictionary<string, object?>
            {
                ["clips"] = clips.Count,
                ["errors"] = errors,
                ["words"] = words,
                ["wer"] = Math.Round((double)errors / words, 4),
                ["meanClipWer"] = Math.Round(clipWers.Average(), 4),
                ["medianS"] = Math.Round(Stats.Median(latencies), 2),
                ["p90S"] = Math.Round(Stats.Percentile(latencies, 0.9), 2),
                ["minS"] = Math.Round(latencies.Min(), 2),
                ["maxS"] = Math.Round(latencies.Max(), 2),
                ["medianRtf"] = Math.Round(Stats.Median(rtfs), 3),
                ["totalRtf"] = Math.Round(latencies.Sum() / audioSeconds, 3),
                ["audioSeconds"] = Math.Round(audioSeconds, 1),
                ["decodeSeconds"] = Math.Round(latencies.Sum(), 1)
            };
            Log.Line($"== {name} {set}: WER {(double)errors / words:P1}, median {Stats.Median(latencies):0.00} s, p90 {Stats.Percentile(latencies, 0.9):0.00} s, RTF {latencies.Sum() / audioSeconds:0.00}");
        }

        summary["sets"] = setSummaries;
        summary["peakRamMbEnd"] = Math.Round(Process.GetCurrentProcess().PeakWorkingSet64 / 1e6);
        var jsonPath = Path.Combine(Paths.Results, $"asr-measure-{name}{tag}-{stamp}.json");
        File.WriteAllText(jsonPath, JsonSerializer.Serialize(summary, Log.Json));
        Log.Line($"Skrevet: {jsonPath}");
    }

    /// <summary>"auto" betyder autodetektion, og sherpa-onnx forventer da en tom streng.</summary>
    public static string LanguageArg(string value) => value.Equals("auto", StringComparison.OrdinalIgnoreCase) ? string.Empty : value;
}
