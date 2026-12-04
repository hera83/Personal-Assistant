using System.Text;
using System.Text.RegularExpressions;

namespace api.Extensions;

/// <summary>
/// Læser Markdown til blokke og tekststykker (step 55), som Word-, Excel- og PDF-eksporten bruger (<see cref="MarkdownDocxWriter"/>,
/// <see cref="MarkdownXlsxWriter"/> og <see cref="MarkdownPdfWriter"/>), så de forstår Markdown ens. Overskrifter (# til ######), afsnit med hårde
/// linjeskift, punktlister og nummererede lister i flere niveauer, afkrydsning ([ ] og [x]), tabeller, kodeblokke, citater og vandrette linjer.
/// I teksten: fed, kursiv, kode og links. Alt andet er almindelig tekst. Ren hjælper.
/// </summary>
public static partial class MarkdownReader
{
    private const int MaxListLevel = 8;

    private static readonly string[] Bullets = ["•", "◦", "▪"];

    /// <summary>Dokumentets blokke i rækkefølge.</summary>
    public static List<MarkdownBlock> Read(string markdown)
    {
        var blocks = new List<MarkdownBlock>();
        var paragraph = new List<string>();
        int? list = null;
        var nextList = 0;
        var counts = new int[MaxListLevel + 1];

        // Linjerne i et almindeligt afsnit bliver ét afsnit. To mellemrum eller \ sidst på en linje giver et linjeskift.
        void Flush(bool keepList = false)
        {
            if (!keepList)
            {
                list = null;
            }

            if (paragraph.Count == 0)
            {
                return;
            }

            blocks.Add(new MarkdownBlock
            {
                Kind = MarkdownBlockKind.Paragraph,
                Lines = [.. paragraph.Select(line => new MarkdownLine(line.TrimEnd().TrimEnd('\\').Trim(),
                    line.EndsWith("  ", StringComparison.Ordinal) || line.EndsWith('\\')))]
            });
            paragraph.Clear();
        }

        var lines = markdown.ReplaceLineEndings("\n").Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            // En tom linje slutter afsnittet, men ikke listen: "1. a", en tom linje og "2. b" er én nummereret liste.
            if (string.IsNullOrWhiteSpace(line))
            {
                Flush(keepList: true);
                continue;
            }

            if (Fence().Match(line) is { Success: true } fence)
            {
                Flush();
                var code = new List<string>();
                for (i++; i < lines.Length && !lines[i].TrimStart().StartsWith(fence.Groups[1].Value, StringComparison.Ordinal); i++)
                {
                    code.Add(lines[i].Replace("\t", "    "));
                }

                blocks.Add(new MarkdownBlock { Kind = MarkdownBlockKind.CodeBlock, CodeLines = code });
                continue;
            }

            if (Heading().Match(line) is { Success: true } heading)
            {
                Flush();
                blocks.Add(new MarkdownBlock
                {
                    Kind = MarkdownBlockKind.Heading,
                    Level = heading.Groups[1].Value.Length,
                    Text = heading.Groups[2].Value.Trim().TrimEnd('#').TrimEnd()
                });
                continue;
            }

            if (Rule().IsMatch(line))
            {
                Flush();
                blocks.Add(new MarkdownBlock { Kind = MarkdownBlockKind.Rule });
                continue;
            }

            if (IsTableRow(line) && i + 1 < lines.Length && TableSeparator().IsMatch(lines[i + 1]))
            {
                Flush();
                var header = Cells(line);
                var rows = new List<List<string>>();
                for (i += 2; i < lines.Length && IsTableRow(lines[i]); i++)
                {
                    rows.Add(Cells(lines[i]));
                }

                i--;
                blocks.Add(new MarkdownBlock { Kind = MarkdownBlockKind.Table, Header = header, Rows = rows });
                continue;
            }

            if (ListItem().Match(line) is { Success: true } item)
            {
                Flush(keepList: true);

                // Et punkt i en liste. Linjer, der er rykket ind under punktet, hører til det.
                var indent = item.Groups[1].Value.Replace("\t", "    ").Length;
                var level = Math.Min(indent / 2, MaxListLevel);
                var text = item.Groups[3].Value;
                bool? isChecked = null;
                var box = TaskBox().Match(text);
                if (box.Success)
                {
                    isChecked = box.Groups[1].Value.Trim().Length > 0;
                    text = text[box.Length..];
                }

                while (i + 1 < lines.Length && !string.IsNullOrWhiteSpace(lines[i + 1]) && Indent(lines[i + 1]) > indent &&
                       !ListItem().IsMatch(lines[i + 1]) && !Fence().IsMatch(lines[i + 1]))
                {
                    text += " " + lines[++i].Trim();
                }

                // En nummereret liste begynder ved 1. Punkterne i samme liste (også efter et punkt i et andet niveau) fortsætter.
                int? listId = null;
                var number = 0;
                if (char.IsDigit(item.Groups[2].Value[0]))
                {
                    if (list is null)
                    {
                        list = nextList++;
                        Array.Clear(counts);
                    }

                    listId = list;
                    number = ++counts[level];
                    Array.Clear(counts, level + 1, counts.Length - level - 1);
                }

                blocks.Add(new MarkdownBlock
                {
                    Kind = MarkdownBlockKind.ListItem,
                    Level = level,
                    Text = text,
                    Checked = isChecked,
                    ListId = listId,
                    Number = number
                });
                continue;
            }

            if (line.TrimStart().StartsWith('>'))
            {
                Flush();
                var parts = new List<string>();
                for (; i < lines.Length && lines[i].TrimStart().StartsWith('>'); i++)
                {
                    parts.Add(lines[i].TrimStart()[1..].Trim());
                }

                i--;
                blocks.Add(new MarkdownBlock { Kind = MarkdownBlockKind.Quote, Text = string.Join(' ', parts.Where(x => x.Length > 0)) });
                continue;
            }

            list = null;
            paragraph.Add(line);
        }

        Flush();
        return blocks;
    }

    /// <summary>Teksten med fed, kursiv, kode og links som tekststykker i rækkefølge.</summary>
    public static List<MarkdownSpan> Inline(string text)
    {
        var spans = new List<MarkdownSpan>();
        Parse(text, bold: false, italic: false, spans);
        return spans;
    }

    /// <summary>Tekststykkerne som ren tekst. Et link står som "tekst (adresse)", når teksten ikke allerede er adressen.</summary>
    public static string PlainText(IEnumerable<MarkdownSpan> spans)
    {
        var text = new StringBuilder();
        foreach (var span in spans)
        {
            text.Append(span.Text);
            if (span.Url is { } url)
            {
                var address = url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ? url["mailto:".Length..] : url;
                if (span.Text != url && span.Text != address)
                {
                    text.Append(" (").Append(address).Append(')');
                }
            }
        }

        return text.ToString();
    }

    /// <summary>Teksten i Markdown (fx en overskrift eller en celle) som ren tekst.</summary>
    public static string PlainText(string markdown) => PlainText(Inline(markdown));

    /// <summary>Punktet foran et listepunkt, som Word viser det: •, ◦ og ▪ i punktlister og 1., a. og i. i nummererede lister efter niveauet.</summary>
    public static string Marker(MarkdownBlock item)
    {
        if (item.ListId is null)
        {
            return Bullets[item.Level % Bullets.Length];
        }

        var number = Math.Max(1, item.Number);
        return (item.Level % 3) switch
        {
            0 => $"{number}.",
            1 => new string((char)('a' + (number - 1) % 26), (number - 1) / 26 + 1) + ".",
            _ => Roman(number) + "."
        };
    }

    private static string Roman(int number)
    {
        (int Value, string Text)[] numerals =
            [(1000, "m"), (900, "cm"), (500, "d"), (400, "cd"), (100, "c"), (90, "xc"), (50, "l"), (40, "xl"), (10, "x"), (9, "ix"), (5, "v"), (4, "iv"), (1, "i")];
        var text = new StringBuilder();
        foreach (var (value, numeral) in numerals)
        {
            for (; number >= value; number -= value)
            {
                text.Append(numeral);
            }
        }

        return text.ToString();
    }

    private static void Parse(string text, bool bold, bool italic, List<MarkdownSpan> spans)
    {
        var plain = new StringBuilder();
        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if (c == '\\' && i + 1 < text.Length && "\\`*_[]()#+-.!|>~".Contains(text[i + 1]))
            {
                plain.Append(text[i + 1]);
                i += 2;
                continue;
            }

            if (c == '`' && text.IndexOf('`', i + 1) is var end and > 0)
            {
                Emit(plain, bold, italic, spans);
                spans.Add(new MarkdownSpan(text[(i + 1)..end], bold, italic, Code: true));
                i = end + 1;
                continue;
            }

            if ((c == '*' || c == '_') && i + 1 < text.Length && text[i + 1] == c && Closing(text, i + 2, new string(c, 2)) is var strongEnd and > 0)
            {
                Emit(plain, bold, italic, spans);
                Parse(text[(i + 2)..strongEnd], true, italic, spans);
                i = strongEnd + 2;
                continue;
            }

            if ((c == '*' || (c == '_' && (i == 0 || !char.IsLetterOrDigit(text[i - 1])))) && i + 1 < text.Length && !char.IsWhiteSpace(text[i + 1]) &&
                Closing(text, i + 1, c.ToString()) is var emEnd and > 0 && (c == '*' || emEnd + 1 >= text.Length || !char.IsLetterOrDigit(text[emEnd + 1])))
            {
                Emit(plain, bold, italic, spans);
                Parse(text[(i + 1)..emEnd], bold, true, spans);
                i = emEnd + 1;
                continue;
            }

            if (c == '[' && Link().Match(text, i) is { Success: true } link && link.Index == i)
            {
                Emit(plain, bold, italic, spans);
                AddLink(link.Groups[1].Value, link.Groups[2].Value.Trim(), bold, italic, spans);
                i += link.Length;
                continue;
            }

            plain.Append(c);
            i++;
        }

        Emit(plain, bold, italic, spans);
    }

    private static void AddLink(string label, string address, bool bold, bool italic, List<MarkdownSpan> spans)
    {
        if (Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" or "mailto")
        {
            spans.Add(new MarkdownSpan(label.Length > 0 ? label : address, bold, italic, Url: address));
            return;
        }

        // Et link uden en adresse, et program kan åbne (fx en relativ sti): teksten og adressen i parentes.
        Parse(label, bold, italic, spans);
        if (address.Length > 0)
        {
            spans.Add(new MarkdownSpan($" ({address})", bold, italic));
        }
    }

    private static void Emit(StringBuilder plain, bool bold, bool italic, List<MarkdownSpan> spans)
    {
        if (plain.Length > 0)
        {
            spans.Add(new MarkdownSpan(plain.ToString(), bold, italic));
            plain.Clear();
        }
    }

    /// <summary>Hvor markøren lukker igen, uden et mellemrum lige før, eller -1.</summary>
    private static int Closing(string text, int start, string marker)
    {
        for (var at = text.IndexOf(marker, start, StringComparison.Ordinal); at > 0; at = text.IndexOf(marker, at + 1, StringComparison.Ordinal))
        {
            if (at > start && !char.IsWhiteSpace(text[at - 1]))
            {
                return at;
            }
        }

        return -1;
    }

    private static bool IsTableRow(string line)
    {
        var trimmed = line.Trim();
        return trimmed.Length > 1 && trimmed.StartsWith('|') && trimmed.EndsWith('|');
    }

    /// <summary>Cellerne i en tabelrække. En lodret streg efter \ hører til teksten.</summary>
    private static List<string> Cells(string line)
    {
        var trimmed = line.Trim();
        trimmed = trimmed[1..^1];
        var cells = new List<string>();
        var cell = new StringBuilder();
        for (var i = 0; i < trimmed.Length; i++)
        {
            if (trimmed[i] == '\\' && i + 1 < trimmed.Length && trimmed[i + 1] == '|')
            {
                cell.Append('|');
                i++;
            }
            else if (trimmed[i] == '|')
            {
                cells.Add(cell.ToString().Trim());
                cell.Clear();
            }
            else
            {
                cell.Append(trimmed[i]);
            }
        }

        cells.Add(cell.ToString().Trim());
        return cells;
    }

    private static int Indent(string line) => line.Length - line.TrimStart().Length + line.TakeWhile(char.IsWhiteSpace).Count(x => x == '\t') * 3;

    [GeneratedRegex(@"^\s{0,3}(#{1,6})\s+(.*)$")]
    private static partial Regex Heading();

    [GeneratedRegex(@"^\s{0,3}(`{3,}|~{3,})")]
    private static partial Regex Fence();

    [GeneratedRegex(@"^\s{0,3}([-*_])(\s*\1){2,}\s*$")]
    private static partial Regex Rule();

    [GeneratedRegex(@"^(\s*)([-*+]|\d{1,9}[.)])\s+(.*)$")]
    private static partial Regex ListItem();

    [GeneratedRegex(@"^\[([ xX])\]\s+")]
    private static partial Regex TaskBox();

    [GeneratedRegex(@"^\s*\|?\s*:?-{2,}:?\s*(\|\s*:?-{2,}:?\s*)*\|?\s*$")]
    private static partial Regex TableSeparator();

    [GeneratedRegex(@"\[([^\]]*)\]\(([^)\s]*)\)")]
    private static partial Regex Link();
}
