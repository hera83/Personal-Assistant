using System.Text;

namespace api.Extensions;

/// <summary>
/// En CSV- eller TSV-fil som en Markdown-tabel (step 53). Skilletegnet (komma, semikolon, tabulator eller lodret streg) findes ud fra de første linjer,
/// medmindre kalderen giver det (.tsv er altid tabulator). Felter i citationstegn, "" som citationstegn og linjeskift i felter følger RFC 4180.
/// Første række er tabellens overskrift, tomme rækker springes over, og alt står som tekst, så ingen tal ændres. Ren hjælper.
/// </summary>
public static class CsvMarkdownConverter
{
    /// <summary>Flere rækker end det her bliver ikke læst (tabellen er så stor, at den ikke kan bruges som tekst).</summary>
    public const int MaxRows = 100_000;

    /// <summary>Flere kolonner end det her bliver ikke med.</summary>
    public const int MaxColumns = 200;

    private static readonly char[] Delimiters = [',', ';', '\t', '|'];

    public static MarkdownConversionResult ToMarkdown(Stream stream, int maxChars = int.MaxValue, char? delimiter = null) =>
        ToMarkdown(MarkdownText.ReadText(stream), maxChars, delimiter);

    public static MarkdownConversionResult ToMarkdown(string text, int maxChars = int.MaxValue, char? delimiter = null)
    {
        text = MarkdownText.Clean(text).ReplaceLineEndings("\n");
        var separator = delimiter ?? DetectDelimiter(text);
        var rows = new List<IReadOnlyList<string>>();
        var size = 0;
        var cutColumns = false;
        var cutRows = false;
        foreach (var record in Parse(text, separator))
        {
            if (record.All(x => x.Trim().Length == 0))
            {
                continue;
            }

            if (rows.Count >= MaxRows || size > maxChars)
            {
                cutRows = rows.Count >= MaxRows;
                break;
            }

            if (record.Count > MaxColumns)
            {
                cutColumns = true;
            }

            var cells = record.Take(MaxColumns).Select(x => MarkdownText.Inline([new MarkdownText.Piece(x)], lineStart: false)).ToList();
            size += cells.Sum(x => x.Length + 3);
            rows.Add(cells);
        }

        var writer = new MarkdownText.Writer(maxChars);
        writer.Block(MarkdownText.Table(rows));

        List<string> warnings = [];
        if (cutColumns)
        {
            warnings.Add($"Kun de første {MaxColumns} kolonner kom med.");
        }

        if (cutRows)
        {
            warnings.Add("Kun de første 100.000 rækker kom med.");
        }

        return writer.Finish(warnings);
    }

    /// <summary>
    /// Skilletegnet med flest felter i de første 20 rækker, når rækkerne har lige mange felter. Er der ingen, der passer, bruges komma, så en fil med
    /// én kolonne bliver til en tabel med én kolonne.
    /// </summary>
    public static char DetectDelimiter(string text)
    {
        var best = ',';
        var bestScore = 0;
        foreach (var candidate in Delimiters)
        {
            var counts = new List<int>();
            foreach (var record in Parse(text, candidate).Take(20))
            {
                if (!record.All(x => x.Length == 0))
                {
                    counts.Add(record.Count);
                }
            }

            if (counts.Count == 0 || counts[0] < 2)
            {
                continue;
            }

            // Hver række, der har lige så mange felter som den første, tæller. Så vinder det tegn, der deler flest rækker ens.
            var score = counts.Count(x => x == counts[0]) * counts[0];
            if (score > bestScore)
            {
                best = candidate;
                bestScore = score;
            }
        }

        return best;
    }

    /// <summary>Records i teksten. Et felt i citationstegn kan have skilletegn og linjeskift i sig, og "" er ét citationstegn.</summary>
    private static IEnumerable<List<string>> Parse(string text, char delimiter)
    {
        var record = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        var wasQuoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    quoted = false;
                }
                else
                {
                    field.Append(c);
                }

                continue;
            }

            if (c == '"' && field.Length == 0 && !wasQuoted)
            {
                quoted = true;
                wasQuoted = true;
            }
            else if (c == delimiter)
            {
                record.Add(field.ToString());
                field.Clear();
                wasQuoted = false;
            }
            else if (c == '\n')
            {
                record.Add(field.ToString());
                field.Clear();
                wasQuoted = false;
                yield return record;
                record = [];
            }
            else
            {
                field.Append(c);
            }
        }

        if (field.Length > 0 || record.Count > 0 || wasQuoted)
        {
            record.Add(field.ToString());
            yield return record;
        }
    }
}
