using System.Text;
using System.Text.Json;

namespace asr;

/// <summary>Samler de nyeste målinger i results/ til en markdown-tabel (til RAPPORT.md). Kør: report</summary>
public static class Report
{
    public static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("| Model | Disk | Indlæsning | WER FLEURS | WER Helle | Median / p90 FLEURS | Median RTF | Spids-RAM |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|");

        var baselinePath = Path.Combine(Paths.Results, "asr-baseline-gemma.json");
        if (File.Exists(baselinePath))
        {
            using var b = JsonDocument.Parse(File.ReadAllText(baselinePath));
            var sets = b.RootElement.GetProperty("sets");
            sb.AppendLine($"| gemma4:e4b (baseline, GPU-server) | – | – | {Pct(sets, "fleurs")} | {Pct(sets, "helle")} | {Num(sets, "fleurs", "medianS")} / {Num(sets, "fleurs", "p90S")} s | {Num(sets, "fleurs", "medianRtf")} | – |");
        }

        var latest = Directory.GetFiles(Paths.Results, "asr-measure-*.json")
            .Select(x => (Path: x, Doc: JsonDocument.Parse(File.ReadAllText(x))))
            .GroupBy(x => x.Doc.RootElement.GetProperty("model").GetString() + "|" +
                          x.Doc.RootElement.GetProperty("language").GetString() + "|" +
                          x.Doc.RootElement.GetProperty("threads").GetInt32() + "|" +
                          (x.Doc.RootElement.GetProperty("sets").TryGetProperty("fleurs", out var f) ? f.GetProperty("clips").GetInt32() : 0))
            .Select(g => g.OrderBy(x => x.Path).Last())
            .OrderBy(x => x.Doc.RootElement.GetProperty("sizeBytes").GetInt64());
        foreach (var (_, doc) in latest)
        {
            var root = doc.RootElement;
            var sets = root.GetProperty("sets");
            sb.AppendLine($"| {root.GetProperty("model").GetString()} ('{root.GetProperty("language").GetString()}', {root.GetProperty("threads").GetInt32()} tråde) | {root.GetProperty("sizeBytes").GetInt64() / 1e6:0} MB | {root.GetProperty("loadS").GetDouble():0.0} s | {Pct(sets, "fleurs")} | {Pct(sets, "helle")} | {Num(sets, "fleurs", "medianS")} / {Num(sets, "fleurs", "p90S")} s | {Num(sets, "fleurs", "medianRtf")} | {root.GetProperty("peakRamMbEnd").GetDouble():0} MB |");
        }

        Console.WriteLine(sb.ToString());
    }

    private static string Pct(JsonElement sets, string set) =>
        sets.TryGetProperty(set, out var s) ? $"{s.GetProperty("wer").GetDouble() * 100:0.0} %" : "–";

    private static string Num(JsonElement sets, string set, string name) =>
        sets.TryGetProperty(set, out var s) ? s.GetProperty(name).GetDouble().ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) : "–";
}
