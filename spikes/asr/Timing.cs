using System.Diagnostics;
using System.Text.Json;
using asr.Audio;

namespace asr;

/// <summary>
/// Ekstra tidsmåling på 5 FLEURS-klip i forskellig længde (ca. 5, 8, 12, 17 og 22 s), hvert kørt flere gange på en varm model.
/// Kør, når maskinen er så rolig som muligt. Kør: timing &lt;model&gt; [--threads 2] [--repeat 3]
/// </summary>
public static class Timing
{
    public static void Run(Args args)
    {
        var model = args.Positional.FirstOrDefault() ?? throw new ArgumentException("Angiv en model.");
        var threads = args.Int("threads", 2);
        var repeat = args.Int("repeat", 3);
        var language = Measure.LanguageArg(args.Option("language") ?? "da");
        var all = Clips.Load("fleurs", 40);
        double[] targets = [5, 8, 12, 17, 22];
        var clips = targets.Select(t => all.OrderBy(x => Math.Abs(x.Seconds - t)).First()).Distinct().ToList();

        using var engine = new Engine(model, language, threads);
        Log.Line($"{model}: indlæst på {engine.LoadSeconds:0.0} s, {threads} tråde, {Environment.ProcessorCount} logiske kerner.");
        engine.Transcribe(Wav.Read(clips[0].Path)); // opvarmning

        var rows = new List<Dictionary<string, object?>>();
        var all_ = new List<double>();
        var rtfs = new List<double>();
        foreach (var clip in clips)
        {
            var samples = Wav.Read(clip.Path);
            var times = new List<double>();
            for (var i = 0; i < repeat; i++) times.Add(engine.Transcribe(samples).Seconds);
            all_.AddRange(times);
            rtfs.AddRange(times.Select(x => x / clip.Seconds));
            rows.Add(new Dictionary<string, object?>
            {
                ["clip"] = clip.Id,
                ["audioS"] = clip.Seconds,
                ["minS"] = Math.Round(times.Min(), 2),
                ["medianS"] = Math.Round(Stats.Median(times), 2),
                ["maxS"] = Math.Round(times.Max(), 2),
                ["rtf"] = Math.Round(Stats.Median(times) / clip.Seconds, 3)
            });
            Log.Line($"{clip.Id}: {clip.Seconds:0.0} s lyd -> min {times.Min():0.00} s, median {Stats.Median(times):0.00} s, maks {times.Max():0.00} s");
        }

        var summary = new Dictionary<string, object?>
        {
            ["model"] = model,
            ["threads"] = threads,
            ["language"] = language,
            ["repeat"] = repeat,
            ["loadS"] = Math.Round(engine.LoadSeconds, 2),
            ["medianS"] = Math.Round(Stats.Median(all_), 2),
            ["p90S"] = Math.Round(Stats.Percentile(all_, 0.9), 2),
            ["medianRtf"] = Math.Round(Stats.Median(rtfs), 3),
            ["peakRamMb"] = Math.Round(Process.GetCurrentProcess().PeakWorkingSet64 / 1e6),
            ["clips"] = rows
        };
        var path = Path.Combine(Paths.Results, $"asr-timing-{model}-{threads}t-{Log.Stamp()}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(summary, Log.Json));
        Log.Line($"{model}: median {Stats.Median(all_):0.00} s, p90 {Stats.Percentile(all_, 0.9):0.00} s, median-RTF {Stats.Median(rtfs):0.00}. Skrevet: {path}");
    }
}
