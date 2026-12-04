using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Exceptions;
using Piece = api.Extensions.MarkdownText.Piece;

namespace api.Extensions;

/// <summary>
/// En PDF-fil som Markdown (step 53), læst med PdfPig. En PDF har kun tegn på bestemte steder, så strukturen gættes ud fra layoutet: ordene samles til
/// linjer, to spalter læses én ad gangen (spalterne findes ud fra et lodret tomrum, som stort set ingen linjer krydser), og linjer bliver til afsnit
/// ud fra linjeafstanden, indrykning og korte sidste linjer. Overskrifter er linjer med større skrift end brødteksten (niveauet følger skriftstørrelsen),
/// eller korte linjer, der kun er fed. Punkter (•, - og 1.) bliver til lister, fed og kursiv følger skriften, og ord, der er delt med bindestreg
/// i linjeskiftet, bliver samlet. Sidehoveder og sidefødder, der går igen på siderne (også sidetal), kommer ikke med. Tabeller bliver ikke genkendt:
/// de står som linjer. Billeder kommer ikke med og står som en advarsel. En PDF uden tekst (scannet) afvises med en forklaring, for der er ingen tekstgenkendelse.
/// Ren hjælper: den læser kun den stream, den får, som skal kunne søges i.
/// </summary>
public static partial class PdfMarkdownConverter
{
    /// <summary>Sider ud over det her bliver ikke læst.</summary>
    public const int MaxPages = 2000;

    private const string BulletGlyphs = "•●▪■◦○▫‣⁃►▶∙";

    private const string DashBullets = "-–—*·";

    public static MarkdownConversionResult ToMarkdown(Stream stream, int maxChars = int.MaxValue)
    {
        PdfDocument document;
        try
        {
            document = PdfDocument.Open(stream);
        }
        catch (PdfDocumentEncryptedException ex)
        {
            throw new ConversionException("PDF-filen er beskyttet med en adgangskode og kan ikke læses. Fjern adgangskoden, og prøv igen.", ex);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new ConversionException("PDF-filen kan ikke læses. Den er ødelagt, eller har en anden filtype, end endelsen siger.", ex);
        }

        using (document)
        {
            var lines = new List<PdfLine>();
            var skipped = 0;
            var images = 0;
            var chars = 0L;
            var limit = maxChars == int.MaxValue ? long.MaxValue : maxChars * 2L + 10_000;
            var pageCount = 0;
            foreach (var page in document.GetPages())
            {
                if (++pageCount > MaxPages || chars > limit)
                {
                    break;
                }

                try
                {
                    var pageLines = ReadPage(page);
                    lines.AddRange(pageLines);
                    chars += pageLines.Sum(x => x.Text.Length + 1);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    skipped++;
                }

                try
                {
                    images += page.GetImages().Count();
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Billederne bliver kun talt. En side, hvor det fejler, har bare ingen billeder med.
                }
            }

            List<string> warnings = [];
            if (images > 0)
            {
                warnings.Add($"{MarkdownText.Count(images, "billede", "billeder")} blev ikke med.");
            }

            if (skipped > 0)
            {
                warnings.Add($"{MarkdownText.Count(skipped, "side", "sider")} kunne ikke læses og blev ikke med.");
            }

            if (pageCount > MaxPages)
            {
                warnings.Add($"Kun de første {MaxPages} sider kom med.");
            }

            lines = RemoveRepeating(lines, Math.Min(pageCount, MaxPages));
            if (lines.Count == 0)
            {
                throw new ConversionException(images > 0
                    ? "PDF-filen har ingen tekst, der kan læses. Den er sandsynligvis scannet (kun billeder), og der er ingen tekstgenkendelse (OCR)."
                    : "PDF-filen har ingen tekst, der kan læses.");
            }

            return Render(Blocks(lines), maxChars, warnings);
        }
    }

    // ----- Linjer -----

    private sealed record PdfWord(string Text, double Left, double Right, double Baseline, double Size, bool Bold, bool Italic);

    private sealed class PdfLine(List<PdfWord> words, int page, double relativeY, int column)
    {
        public List<PdfWord> Words { get; } = words;

        public int Page { get; } = page;

        /// <summary>Linjens højde på siden fra 0 (nederst) til 1 (øverst).</summary>
        public double RelativeY { get; } = relativeY;

        /// <summary>0 og 1 er venstre og højre spalte, -1 er en linje hen over begge (eller en side med én spalte).</summary>
        public int Column { get; } = column;

        public double ColumnRight { get; set; }

        public double Left { get; } = words.Min(x => x.Left);

        public double Right { get; } = words.Max(x => x.Right);

        public double Baseline { get; } = words.Average(x => x.Baseline);

        public double Size { get; } = words.OrderBy(x => x.Size).ElementAt(words.Count / 2).Size;

        public bool AllBold { get; } = words.All(x => x.Bold);

        public string Text { get; } = string.Join(' ', words.Select(x => x.Text));
    }

    private static List<PdfLine> ReadPage(Page page)
    {
        var words = page.GetWords()
            .Where(x => !string.IsNullOrWhiteSpace(x.Text) && x.Letters.Count > 0)
            .Select(ToWord)
            .ToList();
        if (words.Count == 0)
        {
            return [];
        }

        var rows = Rows(words);
        var left = words.Min(x => x.Left);
        var right = words.Max(x => x.Right);
        var gutter = FindGutter(rows, left, right);
        var height = page.Height > 0 ? page.Height : 800;
        var lines = new List<PdfLine>();
        var leftColumn = new List<PdfLine>();
        var rightColumn = new List<PdfLine>();

        void FlushColumns()
        {
            lines.AddRange(leftColumn);
            lines.AddRange(rightColumn);
            leftColumn.Clear();
            rightColumn.Clear();
        }

        foreach (var row in rows)
        {
            var y = row.Average(x => x.Baseline) / height;
            if (gutter is not { } mid)
            {
                lines.Add(new PdfLine(row, page.Number, y, -1));
                continue;
            }

            if (row.Any(x => x.Left < mid - 2 && x.Right > mid + 2))
            {
                FlushColumns();
                lines.Add(new PdfLine(row, page.Number, y, -1));
                continue;
            }

            var leftWords = row.Where(x => (x.Left + x.Right) / 2 < mid).ToList();
            var rightWords = row.Where(x => (x.Left + x.Right) / 2 >= mid).ToList();
            if (leftWords.Count > 0)
            {
                leftColumn.Add(new PdfLine(leftWords, page.Number, y, 0));
            }

            if (rightWords.Count > 0)
            {
                rightColumn.Add(new PdfLine(rightWords, page.Number, y, 1));
            }
        }

        FlushColumns();

        // Højre kant af hver spalte (de fleste linjer slutter dér), til at se, om en linje er kortere end resten.
        foreach (var group in lines.GroupBy(x => x.Column))
        {
            var edges = group.Select(x => x.Right).Order().ToList();
            var edge = edges[Math.Min(edges.Count - 1, (int)(edges.Count * 0.9))];
            foreach (var line in group)
            {
                line.ColumnRight = edge;
            }
        }

        return lines;
    }

    private static PdfWord ToWord(Word word)
    {
        var letters = word.Letters;
        var size = letters.Average(x => x.PointSize);
        var bold = letters.All(x => IsBold(x));
        var italic = letters.All(x => IsItalic(x));
        return new PdfWord(word.Text, word.BoundingBox.Left, word.BoundingBox.Right, letters[0].StartBaseLine.Y, size, bold, italic);
    }

    private static bool IsBold(Letter letter) =>
        letter.FontDetails.IsBold || FontStyle(letter.FontName, "bold", "black", "heavy", "semibold", "demi");

    private static bool IsItalic(Letter letter) =>
        letter.FontDetails.IsItalic || FontStyle(letter.FontName, "italic", "oblique");

    private static bool FontStyle(string? fontName, params string[] names) =>
        fontName is not null && names.Any(x => fontName.Contains(x, StringComparison.OrdinalIgnoreCase));

    /// <summary>Ordene i rækker oppefra og ned (samme grundlinje giver samme række) og fra venstre mod højre i hver række.</summary>
    private static List<List<PdfWord>> Rows(List<PdfWord> words)
    {
        var rows = new List<List<PdfWord>>();
        var baselines = new List<double>();
        foreach (var word in words.OrderByDescending(x => x.Baseline).ThenBy(x => x.Left))
        {
            var index = -1;
            for (var i = rows.Count - 1; i >= 0 && i >= rows.Count - 3; i--)
            {
                if (Math.Abs(word.Baseline - baselines[i]) <= 0.35 * Math.Max(word.Size, rows[i][0].Size))
                {
                    index = i;
                    break;
                }
            }

            if (index < 0)
            {
                rows.Add([word]);
                baselines.Add(word.Baseline);
            }
            else
            {
                rows[index].Add(word);
            }
        }

        foreach (var row in rows)
        {
            row.Sort((a, b) => a.Left.CompareTo(b.Left));
        }

        return rows;
    }

    /// <summary>
    /// X-værdien midt i et lodret tomrum, hvis siden har to spalter med tekst: et tomrum på mindst 8 punkter i midten, som højst 10 % af rækkerne
    /// krydser, med mindst en fjerdedel af ordene på hver side og linjer, der fylder det meste af spalten (ellers er det en tabel).
    /// </summary>
    private static double? FindGutter(List<List<PdfWord>> rows, double left, double right)
    {
        var width = right - left;
        var total = rows.Sum(x => x.Count);
        if (rows.Count < 8 || width < 200 || total < 40)
        {
            return null;
        }

        var bins = new int[(int)Math.Ceiling(width) + 2];
        var stamp = new int[bins.Length];
        for (var r = 0; r < rows.Count; r++)
        {
            foreach (var word in rows[r])
            {
                var from = Math.Clamp((int)Math.Floor(word.Left - left), 0, bins.Length - 1);
                var to = Math.Clamp((int)Math.Ceiling(word.Right - left), 0, bins.Length - 1);
                for (var b = from; b <= to; b++)
                {
                    if (stamp[b] != r + 1)
                    {
                        stamp[b] = r + 1;
                        bins[b]++;
                    }
                }
            }
        }

        var allowed = Math.Max(1, (int)(rows.Count * 0.10));
        var from25 = (int)(width * 0.25);
        var to75 = (int)(width * 0.75);
        var bestStart = -1;
        var bestLength = 0;
        for (var b = from25; b <= to75;)
        {
            if (bins[b] > allowed)
            {
                b++;
                continue;
            }

            var start = b;
            while (b <= to75 && bins[b] <= allowed)
            {
                b++;
            }

            if (b - start > bestLength)
            {
                bestStart = start;
                bestLength = b - start;
            }
        }

        if (bestLength < 8)
        {
            return null;
        }

        var gapStart = left + bestStart;
        var gapEnd = left + bestStart + bestLength;
        var mid = (gapStart + gapEnd) / 2;
        var leftWords = rows.SelectMany(x => x).Count(x => (x.Left + x.Right) / 2 < mid);
        var rightWords = total - leftWords;
        if (leftWords < total * 0.25 || rightWords < total * 0.25)
        {
            return null;
        }

        var leftWidths = new List<double>();
        var rightWidths = new List<double>();
        foreach (var row in rows)
        {
            var l = row.Where(x => (x.Left + x.Right) / 2 < mid && x.Right <= gapEnd + 2).ToList();
            var r = row.Where(x => (x.Left + x.Right) / 2 >= mid && x.Left >= gapStart - 2).ToList();
            if (l.Count > 0)
            {
                leftWidths.Add(l.Max(x => x.Right) - l.Min(x => x.Left));
            }

            if (r.Count > 0)
            {
                rightWidths.Add(r.Max(x => x.Right) - r.Min(x => x.Left));
            }
        }

        return Median(leftWidths) >= 0.55 * (gapStart - left) && Median(rightWidths) >= 0.55 * (right - gapEnd) ? mid : null;
    }

    private static double Median(List<double> values)
    {
        if (values.Count == 0)
        {
            return 0;
        }

        values.Sort();
        return values[values.Count / 2];
    }

    /// <summary>Sidehoveder, sidefødder og sidetal: linjer øverst eller nederst, hvis tekst (med tal som #) går igen på mindst halvdelen af siderne.</summary>
    private static List<PdfLine> RemoveRepeating(List<PdfLine> lines, int pages)
    {
        if (pages < 3)
        {
            return lines;
        }

        string Key(PdfLine line) => DigitRun().Replace(line.Text.Trim().ToLowerInvariant(), "#");
        bool InBand(PdfLine line) => line.RelativeY >= 0.9 || line.RelativeY <= 0.1;

        var counts = lines.Where(InBand).GroupBy(Key).ToDictionary(x => x.Key, x => x.Select(y => y.Page).Distinct().Count());
        var minimum = Math.Max(3, pages / 2);
        return lines.Where(x => !InBand(x) || counts.GetValueOrDefault(Key(x)) < minimum).ToList();
    }

    // ----- Afsnit -----

    private enum BlockKind
    {
        Paragraph,
        Heading,
        Item
    }

    private sealed class Block(BlockKind kind, PdfLine first)
    {
        public BlockKind Kind { get; } = kind;

        public int Level { get; set; }

        public bool Ordered { get; set; }

        public int? Number { get; set; }

        public double MarkerLeft { get; set; }

        public double TextLeft { get; set; }

        public PdfLine Last { get; set; } = first;

        public List<Piece> Pieces { get; } = [];
    }

    private static List<Block> Blocks(List<PdfLine> lines)
    {
        var body = BodySize(lines);
        var headingSizes = lines
            .Where(x => x.Size >= body * 1.12 && x.Size >= body + 1 && x.Text.Length <= 200)
            .Select(x => Math.Round(x.Size * 2) / 2).Distinct().OrderByDescending(x => x).ToList();
        var pitch = LinePitch(lines, body);
        var boldLevel = Math.Min(headingSizes.Count + 1, 6);
        if (headingSizes.Count == 0)
        {
            boldLevel = 2;
        }

        var blocks = new List<Block>();
        Block? current = null;
        var listBase = double.NaN;
        int? lastNumber = null;
        PdfLine? previous = null;
        foreach (var line in lines)
        {
            var level = HeadingLevel(line, body, headingSizes, boldLevel, previous, pitch);
            var marker = level > 0 ? null : ListMarker(line, lastNumber, current is { Kind: BlockKind.Item } or { Kind: BlockKind.Paragraph });
            var continues = current is not null && previous is not null && Continues(current, previous, line, level, marker is not null, pitch);

            if (continues)
            {
                AppendLine(current!, line, marker);
            }
            else
            {
                if (marker is not null)
                {
                    if (double.IsNaN(listBase) || current is not { Kind: BlockKind.Item })
                    {
                        listBase = line.Left;
                    }

                    current = new Block(BlockKind.Item, line)
                    {
                        Ordered = marker.Ordered,
                        Number = marker.Number,
                        MarkerLeft = line.Left,
                        TextLeft = marker.Words.Count > 0 ? marker.Words[0].Left : line.Left,
                        Level = Math.Clamp((int)Math.Round((line.Left - listBase) / Math.Max(1, line.Size * 1.6)), 0, 3)
                    };
                    lastNumber = marker.Number;
                    AddWords(current, marker.Words);
                }
                else
                {
                    current = new Block(level > 0 ? BlockKind.Heading : BlockKind.Paragraph, line) { Level = level };
                    if (level > 0 || current.Kind == BlockKind.Paragraph)
                    {
                        lastNumber = null;
                    }

                    AddWords(current, line.Words);
                }

                blocks.Add(current);
            }

            current!.Last = line;
            previous = line;
        }

        return blocks;
    }

    private static double BodySize(List<PdfLine> lines) =>
        lines.GroupBy(x => Math.Round(x.Size * 2) / 2).OrderByDescending(x => x.Sum(y => y.Text.Length)).First().Key;

    /// <summary>Afstanden mellem to linjer i brødteksten (grundlinje til grundlinje): medianen, ellers 1,2 gange skriften.</summary>
    private static double LinePitch(List<PdfLine> lines, double body)
    {
        var gaps = new List<double>();
        for (var i = 1; i < lines.Count; i++)
        {
            var gap = lines[i - 1].Baseline - lines[i].Baseline;
            if (lines[i].Page == lines[i - 1].Page && Math.Abs(lines[i].Size - body) < 0.6 && Math.Abs(lines[i - 1].Size - body) < 0.6 &&
                gap > 0.8 * body && gap < 2.6 * body)
            {
                gaps.Add(gap);
            }
        }

        return gaps.Count >= 3 ? Median(gaps) : body * 1.2;
    }

    private static int HeadingLevel(PdfLine line, double body, List<double> sizes, int boldLevel, PdfLine? previous, double pitch)
    {
        var rounded = Math.Round(line.Size * 2) / 2;
        var index = sizes.IndexOf(rounded);
        if (index >= 0 && line.Text.Length <= 200)
        {
            return Math.Min(index + 1, 4);
        }

        // En kort, fed linje i brødtekstens størrelse er en overskrift, når den står for sig selv.
        var standsAlone = previous is null || previous.Page != line.Page || previous.Baseline - line.Baseline > 1.25 * pitch ||
                          !(previous.AllBold && Math.Abs(previous.Size - line.Size) < 0.6) && previous.Right < previous.ColumnRight - 2 * previous.Size;
        return line.AllBold && Math.Abs(line.Size - body) < 0.8 && line.Text.Length is >= 2 and <= 90 && standsAlone &&
               !EndsWithPunctuation(line.Text) && line.Text.Any(char.IsLetter)
            ? boldLevel
            : 0;
    }

    private static bool EndsWithPunctuation(string text)
    {
        var last = text.TrimEnd().TrimEnd('"', '”', '»', ')', ']').LastOrDefault();
        return last is '.' or ',' or ';' or '!' or '?';
    }

    private static bool EndsSentence(string text)
    {
        var last = text.TrimEnd().TrimEnd('"', '”', '»', ')', ']').LastOrDefault();
        return last is '.' or '!' or '?' or ':' or ';';
    }

    private sealed record Marker(bool Ordered, int? Number, List<PdfWord> Words);

    /// <summary>Begynder linjen et punkt i en liste (•, - eller 1.)? Giver ordene efter mærket. Et tal tæller kun som nummer 1 eller næste nummer i en liste.</summary>
    private static Marker? ListMarker(PdfLine line, int? lastNumber, bool _)
    {
        var first = line.Words[0].Text;
        var rest = line.Words.Skip(1).ToList();
        if (first.Length == 1 && (BulletGlyphs.Contains(first[0]) || (DashBullets.Contains(first[0]) && rest.Count > 0)))
        {
            return rest.Count > 0 ? new Marker(false, null, rest) : null;
        }

        if (first.Length > 1 && BulletGlyphs.Contains(first[0]) && char.IsLetterOrDigit(first[1]))
        {
            return new Marker(false, null, [line.Words[0] with { Text = first[1..] }, .. rest]);
        }

        if (rest.Count == 0)
        {
            return null;
        }

        var number = NumberMarker().Match(first);
        if (number.Success)
        {
            var value = int.Parse(number.Groups[1].Value, CultureInfo.InvariantCulture);
            return value == 1 || (lastNumber is { } last && value == last + 1) ? new Marker(true, value, rest) : null;
        }

        return LetterMarker().IsMatch(first) ? new Marker(true, null, rest) : null;
    }

    private static bool Continues(Block current, PdfLine previous, PdfLine line, int level, bool isItem, double pitch)
    {
        if (isItem)
        {
            return false;
        }

        var samePage = previous.Page == line.Page;
        var gap = previous.Baseline - line.Baseline;
        if (current.Kind == BlockKind.Heading)
        {
            return level == current.Level && level > 0 && samePage && gap > 0 && gap <= 1.6 * line.Size && previous.Column == line.Column;
        }

        if (level > 0 || Math.Abs(previous.Size - line.Size) > 0.8)
        {
            return false;
        }

        if (!samePage)
        {
            // Et afsnit, der fortsætter på næste side: forrige linje sluttede ikke en sætning, og den nye begynder med lille bogstav.
            return !EndsSentence(previous.Text) && line.Text.Length > 0 && char.IsLower(line.Text[0]);
        }

        if (gap <= 0 || gap > 1.35 * pitch + 0.5 || previous.Column != line.Column)
        {
            return false;
        }

        if (current.Kind == BlockKind.Item)
        {
            return line.Left >= current.MarkerLeft + 0.5 * line.Size;
        }

        if (line.Left - previous.Left > 1.2 * line.Size && EndsSentence(previous.Text))
        {
            return false;
        }

        return !(previous.Right < previous.ColumnRight - 2.5 * previous.Size && EndsSentence(previous.Text));
    }

    private static void AppendLine(Block block, PdfLine line, Marker? marker) => AddWords(block, line.Words);

    private static void AddWords(Block block, List<PdfWord> words)
    {
        if (words.Count == 0)
        {
            return;
        }

        var last = block.Pieces.Count > 0 ? block.Pieces[^1] : null;
        var joinHyphen = last is not null && HyphenatedEnd(last.Text) && char.IsLower(words[0].Text[0]) && !ConnectingWords.Contains(FirstWord(words[0].Text));
        if (joinHyphen)
        {
            block.Pieces[^1] = last! with { Text = last.Text[..^1] };
        }
        else if (last is not null)
        {
            block.Pieces.Add(new Piece(" "));
        }

        for (var i = 0; i < words.Count; i++)
        {
            if (i > 0)
            {
                block.Pieces.Add(new Piece(" "));
            }

            var word = words[i];
            block.Pieces.Add(new Piece(word.Text, word.Bold, word.Italic));
        }
    }

    private static readonly HashSet<string> ConnectingWords = new(StringComparer.OrdinalIgnoreCase) { "og", "eller", "samt", "til", "i", "på", "med", "and", "or" };

    private static string FirstWord(string text) => text.Split(' ', 2)[0];

    private static bool HyphenatedEnd(string text) =>
        text.Length >= 3 && text[^1] == '-' && char.IsLetter(text[^2]);

    // ----- Skrivning -----

    private static MarkdownConversionResult Render(List<Block> blocks, int maxChars, List<string> warnings)
    {
        var writer = new MarkdownText.Writer(maxChars);
        var list = new MarkdownText.ListState();
        var inList = false;
        foreach (var block in blocks)
        {
            if (writer.IsFull)
            {
                break;
            }

            switch (block.Kind)
            {
                case BlockKind.Heading:
                    var plain = block.Pieces.Select(x => x with { Bold = false, Italic = false });
                    writer.Block(MarkdownText.Heading(block.Level, MarkdownText.Inline(plain, lineStart: false)));
                    list.Reset();
                    inList = false;
                    break;
                case BlockKind.Item:
                    var item = list.Item(block.Level, block.Ordered, MarkdownText.Inline(block.Pieces), block.Number);
                    if (inList)
                    {
                        writer.Line(item);
                    }
                    else
                    {
                        writer.Block(item);
                    }

                    inList = true;
                    break;
                default:
                    writer.Block(MarkdownText.Inline(block.Pieces));
                    list.Reset();
                    inList = false;
                    break;
            }
        }

        return writer.Finish(warnings);
    }

    [GeneratedRegex(@"\d+")]
    private static partial Regex DigitRun();

    [GeneratedRegex(@"^\(?(\d{1,3})[.)]$")]
    private static partial Regex NumberMarker();

    [GeneratedRegex(@"^\(?[a-z][.)]$")]
    private static partial Regex LetterMarker();
}
