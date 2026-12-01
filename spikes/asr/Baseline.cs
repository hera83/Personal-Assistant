using System.Globalization;
using System.Text;
using System.Text.Json;
using asr.Text;

namespace asr;

/// <summary>
/// Gemma-baselinen (gemma4:e4b-it-qat via chat, tale-spiket 2026-11-25) regnet om med denne spikes WordErrorRate på præcis de samme klip,
/// så tallene kan sammenlignes direkte med de nye modeller. Kør: baseline
/// </summary>
public static class Baseline
{
    public const string Model = "gemma4:e4b-it-qat|chat";

    public static void Run()
    {
        var summary = new Dictionary<string, object?> { ["model"] = Model, ["source"] = "spikes/tale/results (2026-11-25)" };
        var sets = new Dictionary<string, object?>();
        foreach (var (set, file) in new[] { ("fleurs", "stt-fleurs-20261125-085811.csv"), ("helle", "stt-helle-20261125-090420.csv") })
        {
            var clips = Clips.Load(set).ToDictionary(x => x.Id);
            var rows = ReadCsv(Path.Combine(Paths.TaleResults, file)).Where(x => x["model"] == Model).ToList();
            int errors = 0, words = 0;
            var latencies = new List<double>();
            var rtfs = new List<double>();
            using var csv = new CsvFile(Path.Combine(Paths.Results, $"asr-baseline-gemma-{set}.csv"),
                "model", "set", "clip", "seconds", "latencyS", "rtf", "wer", "errors", "words", "reference", "hypothesis", "raw");
            foreach (var row in rows)
            {
                var clip = clips[row["clip"]];
                var raw = row["raw"];
                var wer = WordErrorRate.Compute(clip.Reference, raw);
                var latency = double.Parse(row["latencyS"], CultureInfo.InvariantCulture);
                errors += wer.Errors;
                words += wer.ReferenceWords;
                latencies.Add(latency);
                rtfs.Add(latency / clip.Seconds);
                csv.Row(Model, set, clip.Id, clip.Seconds, latency, latency / clip.Seconds, wer.Wer, wer.Errors, wer.ReferenceWords,
                    wer.ReferenceNormalized, wer.HypothesisNormalized, raw);
            }

            sets[set] = new Dictionary<string, object?>
            {
                ["clips"] = rows.Count,
                ["errors"] = errors,
                ["words"] = words,
                ["wer"] = Math.Round((double)errors / words, 4),
                ["medianS"] = Math.Round(Stats.Median(latencies), 2),
                ["p90S"] = Math.Round(Stats.Percentile(latencies, 0.9), 2),
                ["medianRtf"] = Math.Round(Stats.Median(rtfs), 3)
            };
            Log.Line($"{Model} {set}: {rows.Count} klip, WER {(double)errors / words:P1}, median {Stats.Median(latencies):0.00} s, p90 {Stats.Percentile(latencies, 0.9):0.00} s (GPU-server)");
        }

        summary["sets"] = sets;
        File.WriteAllText(Path.Combine(Paths.Results, "asr-baseline-gemma.json"), JsonSerializer.Serialize(summary, Log.Json));
    }

    /// <summary>Læser tale-spikets CSV (semikolon, anførselstegn, UTF-8 med BOM).</summary>
    private static List<Dictionary<string, string>> ReadCsv(string path)
    {
        var text = File.ReadAllText(path, new UTF8Encoding(true)).TrimStart('﻿');
        var records = new List<List<string>>();
        var record = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else field.Append(c);
            }
            else if (c == '"') quoted = true;
            else if (c == ';') { record.Add(field.ToString()); field.Clear(); }
            else if (c == '\n' || c == '\r')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                record.Add(field.ToString());
                field.Clear();
                if (record.Count > 1 || record[0].Length > 0) records.Add(record);
                record = [];
            }
            else field.Append(c);
        }

        if (field.Length > 0 || record.Count > 0) { record.Add(field.ToString()); records.Add(record); }
        var header = records[0];
        return records.Skip(1).Select(r => header.Select((h, i) => (h, v: i < r.Count ? r[i] : string.Empty)).ToDictionary(x => x.h, x => x.v)).ToList();
    }
}
