using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using asr.Text;

namespace asr;

/// <summary>
/// Whisper kan falde i en løkke og gentage det samme ord eller stavelse, til den løber tør for tokens ("betalelsen betalelsen ...").
/// Her regnes WER igen på de gemte rå svar, hvor løkker er klippet væk, så det ses, hvor meget en simpel gentagelsesvagt i step 28 vil hjælpe.
/// Ændrer ikke målingerne. Kør: rescore
/// </summary>
public static partial class Rescore
{
    public static void Run()
    {
        var latest = Directory.GetFiles(Paths.Results, "asr-measure-*.csv")
            .Where(x => !x.Contains("-smoke-"))
            .GroupBy(x => Path.GetFileName(x).Split("-20")[0])
            .Select(g => g.OrderBy(x => x).Last())
            .OrderBy(x => x)
            .ToList();

        var summary = new Dictionary<string, object?>();
        foreach (var file in latest)
        {
            var rows = ReadRows(file);
            var model = rows[0]["model"];
            var perSet = new Dictionary<string, object?>();
            foreach (var set in rows.Select(x => x["set"]).Distinct())
            {
                var clips = Clips.Load(set).ToDictionary(x => x.Id);
                int rawErrors = 0, trimmedErrors = 0, words = 0, loops = 0;
                var loopClips = new List<string>();
                foreach (var row in rows.Where(x => x["set"] == set))
                {
                    var clip = clips[row["clip"]];
                    var raw = row["raw"];
                    var trimmed = CollapseLoops(raw);
                    var a = WordErrorRate.Compute(clip.Reference, raw);
                    var b = WordErrorRate.Compute(clip.Reference, trimmed);
                    rawErrors += a.Errors;
                    trimmedErrors += b.Errors;
                    words += a.ReferenceWords;
                    if (trimmed != raw)
                    {
                        loops++;
                        loopClips.Add(clip.Id);
                    }
                }

                perSet[set] = new Dictionary<string, object?>
                {
                    ["wer"] = Math.Round((double)rawErrors / words, 4),
                    ["werWithoutLoops"] = Math.Round((double)trimmedErrors / words, 4),
                    ["clipsWithLoops"] = loops,
                    ["loopClips"] = loopClips
                };
                Log.Line($"{model} {set}: WER {(double)rawErrors / words:P1}, uden løkker {(double)trimmedErrors / words:P1}, {loops} klip med løkker {string.Join(",", loopClips)}");
            }

            summary[model] = perSet;
        }

        File.WriteAllText(Path.Combine(Paths.Results, "asr-rescore.json"), JsonSerializer.Serialize(summary, Log.Json));
    }

    /// <summary>Klipper gentagelser væk: en tegnfølge på mindst 2 tegn, der gentages 4 gange eller mere i træk, og en ordfølge på 1-4 ord, der gentages mindst 3 gange i træk.</summary>
    public static string CollapseLoops(string text)
    {
        var result = CharLoop().Replace(text, "$1");
        result = WordLoop().Replace(result, "$1");
        return result;
    }

    [GeneratedRegex(@"(\p{L}{2,}?)\1{3,}\p{L}*", RegexOptions.IgnoreCase)]
    private static partial Regex CharLoop();

    [GeneratedRegex(@"\b(\p{L}+(?:\s+\p{L}+){0,3})(?:[\s,.]+\1\b){2,}", RegexOptions.IgnoreCase)]
    private static partial Regex WordLoop();

    private static List<Dictionary<string, string>> ReadRows(string path)
    {
        string lines;
        using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        using (var reader = new StreamReader(stream, new UTF8Encoding(true)))
        {
            lines = reader.ReadToEnd().TrimStart('﻿');
        }
        var records = new List<List<string>>();
        var record = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < lines.Length; i++)
        {
            var c = lines[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < lines.Length && lines[i + 1] == '"') { field.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else field.Append(c);
            }
            else if (c == '"') quoted = true;
            else if (c == ';') { record.Add(field.ToString()); field.Clear(); }
            else if (c == '\n' || c == '\r')
            {
                if (c == '\r' && i + 1 < lines.Length && lines[i + 1] == '\n') i++;
                record.Add(field.ToString());
                field.Clear();
                if (record.Count > 1 || record[0].Length > 0) records.Add(record);
                record = [];
            }
            else field.Append(c);
        }

        var header = records[0];
        return records.Skip(1).Select(r => header.Select((h, i) => (h, v: i < r.Count ? r[i] : string.Empty)).ToDictionary(x => x.h, x => x.v)).ToList();
    }
}
