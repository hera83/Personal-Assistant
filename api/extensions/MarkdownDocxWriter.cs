using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace api.Extensions;

/// <summary>
/// Markdown som et Word-dokument (DOCX, step 25): referater og Markdown-dokumenter som leverancerne. Overskrifter (# til ######) får Words
/// typografier Overskrift 1-6, så de står i navigationsruden. Afsnit, hårde linjeskift, punktlister og nummererede lister i flere niveauer,
/// afkrydsning ([ ] og [x]), tabeller, kodeblokke, citater, vandrette linjer, fed, kursiv, kode og links (http, https og mailto som rigtige
/// links). Alt andet bliver almindelig tekst. Sproget er dansk, så Word stavekontrollerer på dansk. Ren hjælper.
/// </summary>
public static partial class MarkdownDocxWriter
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    private const int BulletList = 1;
    private const int FirstNumberedList = 2;
    private const string Font = "Calibri";
    private const string CodeFont = "Consolas";

    private static readonly string[] Bullets = ["•", "◦", "▪"];

    /// <summary>Dokumentet som bytes. title bliver dokumentets titel i egenskaberne (fx filnavnet uden endelse).</summary>
    public static byte[] Write(string markdown, string? title = null)
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var main = document.AddMainDocumentPart();
            main.AddNewPart<StyleDefinitionsPart>().Styles = Styles();
            var numbering = main.AddNewPart<NumberingDefinitionsPart>();
            numbering.Numbering = new Numbering(Abstract(0, NumberFormatValues.Bullet), Abstract(1, NumberFormatValues.Decimal),
                new NumberingInstance(new AbstractNumId { Val = 0 }) { NumberID = BulletList });

            var body = new Body();
            new Builder(main, numbering.Numbering, body).Add(markdown);
            body.Append(new SectionProperties(
                new PageSize { Width = 11906, Height = 16838 },
                new PageMargin { Top = 1418, Right = 1134, Bottom = 1418, Left = 1134, Header = 709, Footer = 709, Gutter = 0 }));
            main.Document = new Document(body);

            if (!string.IsNullOrWhiteSpace(title))
            {
                document.PackageProperties.Title = Clean(title.Trim());
            }

            document.PackageProperties.Language = "da-DK";
        }

        return stream.ToArray();
    }

    /// <summary>Bygger dokumentets krop linje for linje.</summary>
    private sealed class Builder(MainDocumentPart main, Numbering numbering, Body body)
    {
        private readonly List<string> _paragraph = [];
        private int? _numberedList;
        private int _nextNumber = FirstNumberedList;

        public void Add(string markdown)
        {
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
                    i = CodeBlock(lines, i + 1, fence.Groups[1].Value);
                    continue;
                }

                if (Heading().Match(line) is { Success: true } heading)
                {
                    Flush();
                    var level = heading.Groups[1].Value.Length;
                    body.Append(Paragraph($"Heading{level}", Inline(heading.Groups[2].Value.Trim().TrimEnd('#').TrimEnd())));
                    continue;
                }

                if (Rule().IsMatch(line))
                {
                    Flush();
                    body.Append(new Paragraph(new ParagraphProperties(new ParagraphBorders(
                        new BottomBorder { Val = BorderValues.Single, Size = 6, Space = 1, Color = "A0A0A0" }))));
                    continue;
                }

                if (IsTableRow(line) && i + 1 < lines.Length && TableSeparator().IsMatch(lines[i + 1]))
                {
                    Flush();
                    i = Table(lines, i);
                    continue;
                }

                if (ListItem().Match(line) is { Success: true } item)
                {
                    Flush(keepList: true);
                    i = ListItemParagraph(lines, i, item);
                    continue;
                }

                if (line.TrimStart().StartsWith('>'))
                {
                    Flush();
                    i = Quote(lines, i);
                    continue;
                }

                _numberedList = null;
                _paragraph.Add(line);
            }

            Flush();
        }

        /// <summary>Linjerne i et almindeligt afsnit bliver ét afsnit. To mellemrum eller \ sidst på en linje giver et linjeskift.</summary>
        private void Flush(bool keepList = false)
        {
            if (!keepList)
            {
                _numberedList = null;
            }

            if (_paragraph.Count == 0)
            {
                return;
            }

            var paragraph = Paragraph(null);
            for (var i = 0; i < _paragraph.Count; i++)
            {
                var line = _paragraph[i];
                var hardBreak = line.EndsWith("  ", StringComparison.Ordinal) || line.EndsWith('\\');
                var text = line.TrimEnd().TrimEnd('\\').Trim();
                paragraph.Append(Inline(text));
                if (i < _paragraph.Count - 1)
                {
                    paragraph.Append(hardBreak ? new Run(new Break()) : TextRun(" ", null));
                }
            }

            body.Append(paragraph);
            _paragraph.Clear();
        }

        private int CodeBlock(string[] lines, int start, string fence)
        {
            var i = start;
            for (; i < lines.Length && !lines[i].TrimStart().StartsWith(fence, StringComparison.Ordinal); i++)
            {
                body.Append(Paragraph("CodeBlock", [TextRun(lines[i].Replace("\t", "    "), null)]));
            }

            return i;
        }

        /// <summary>Et punkt i en liste. Linjer, der er rykket ind under punktet, hører til det.</summary>
        private int ListItemParagraph(string[] lines, int index, Match item)
        {
            var indent = item.Groups[1].Value.Replace("\t", "    ").Length;
            var level = Math.Min(indent / 2, 8);
            var numbered = char.IsDigit(item.Groups[2].Value[0]);
            var text = item.Groups[3].Value;
            var box = TaskBox().Match(text);
            if (box.Success)
            {
                text = (box.Groups[1].Value.Trim().Length > 0 ? "☒ " : "☐ ") + text[box.Length..];
            }

            var i = index;
            while (i + 1 < lines.Length && !string.IsNullOrWhiteSpace(lines[i + 1]) && Indent(lines[i + 1]) > indent &&
                   !ListItem().IsMatch(lines[i + 1]) && !Fence().IsMatch(lines[i + 1]))
            {
                text += " " + lines[++i].Trim();
            }

            var number = numbered ? NumberedList(level) : BulletList;
            var paragraph = new Paragraph(new ParagraphProperties(new ParagraphStyleId { Val = "ListParagraph" },
                new NumberingProperties(new NumberingLevelReference { Val = level }, new NumberingId { Val = number })));
            paragraph.Append(Inline(text.Trim()));
            body.Append(paragraph);
            return i;
        }

        /// <summary>En nummereret liste begynder ved 1. Punkterne i samme liste (også efter et punkt i et andet niveau) fortsætter.</summary>
        private int NumberedList(int level)
        {
            if (_numberedList is { } current && level > 0)
            {
                return current;
            }

            if (_numberedList is null)
            {
                var id = _nextNumber++;
                numbering.Append(new NumberingInstance(new AbstractNumId { Val = 1 },
                    new LevelOverride(new StartOverrideNumberingValue { Val = 1 }) { LevelIndex = 0 }) { NumberID = id });
                _numberedList = id;
            }

            return _numberedList.Value;
        }

        private int Quote(string[] lines, int index)
        {
            var i = index;
            var parts = new List<string>();
            for (; i < lines.Length && lines[i].TrimStart().StartsWith('>'); i++)
            {
                parts.Add(lines[i].TrimStart()[1..].Trim());
            }

            body.Append(Paragraph("Quote", Inline(string.Join(' ', parts.Where(x => x.Length > 0)))));
            return i - 1;
        }

        private int Table(string[] lines, int index)
        {
            var header = Cells(lines[index]);
            var rows = new List<List<string>>();
            var i = index + 2;
            for (; i < lines.Length && IsTableRow(lines[i]); i++)
            {
                rows.Add(Cells(lines[i]));
            }

            var columns = Math.Max(1, header.Count);
            var border = new Func<OpenXmlElement[]>(() =>
            [
                new TopBorder { Val = BorderValues.Single, Size = 4, Color = "A0A0A0" },
                new LeftBorder { Val = BorderValues.Single, Size = 4, Color = "A0A0A0" },
                new BottomBorder { Val = BorderValues.Single, Size = 4, Color = "A0A0A0" },
                new RightBorder { Val = BorderValues.Single, Size = 4, Color = "A0A0A0" },
                new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4, Color = "A0A0A0" },
                new InsideVerticalBorder { Val = BorderValues.Single, Size = 4, Color = "A0A0A0" }
            ]);
            var table = new Table(new TableProperties(
                new TableWidth { Width = "5000", Type = TableWidthUnitValues.Pct },
                new TableBorders(border()),
                new TableCellMarginDefault(new TopMargin { Width = "40", Type = TableWidthUnitValues.Dxa },
                    new TableCellLeftMargin { Width = 80, Type = TableWidthValues.Dxa },
                    new BottomMargin { Width = "40", Type = TableWidthUnitValues.Dxa },
                    new TableCellRightMargin { Width = 80, Type = TableWidthValues.Dxa })));
            table.Append(new TableGrid(Enumerable.Range(0, columns).Select(_ => new GridColumn { Width = (9638 / columns).ToString() })));
            table.Append(Row(header, columns, isHeader: true));
            foreach (var row in rows)
            {
                table.Append(Row(row, columns, isHeader: false));
            }

            body.Append(table);

            // Word kræver et afsnit mellem to tabeller, og afstanden efter tabellen ligner afstanden efter et afsnit.
            body.Append(new Paragraph());
            return i - 1;
        }

        private TableRow Row(List<string> cells, int columns, bool isHeader)
        {
            var row = new TableRow();
            if (isHeader)
            {
                row.Append(new TableRowProperties(new TableHeader()));
            }

            for (var c = 0; c < columns; c++)
            {
                var runs = Inline(c < cells.Count ? cells[c] : string.Empty);
                if (isHeader)
                {
                    foreach (var run in runs.OfType<Run>())
                    {
                        (run.RunProperties ??= new RunProperties()).Bold = new Bold();
                    }
                }

                var paragraph = Paragraph("TableText", runs);
                var properties = isHeader
                    ? new TableCellProperties(new Shading { Val = ShadingPatternValues.Clear, Fill = "EDEDED", Color = "auto" })
                    : new TableCellProperties();
                row.Append(new TableCell(properties, paragraph));
            }

            return row;
        }

        /// <summary>Teksten med fed, kursiv, kode og links som runs (og hyperlinks).</summary>
        private OpenXmlElement[] Inline(string text)
        {
            var elements = new List<OpenXmlElement>();
            Parse(text, bold: false, italic: false, elements);
            return [.. elements];
        }

        private void Parse(string text, bool bold, bool italic, List<OpenXmlElement> elements)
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
                    Emit(plain, bold, italic, elements);
                    elements.Add(TextRun(text[(i + 1)..end], Properties(bold, italic, code: true)));
                    i = end + 1;
                    continue;
                }

                if ((c == '*' || c == '_') && i + 1 < text.Length && text[i + 1] == c && Closing(text, i + 2, new string(c, 2)) is var strongEnd and > 0)
                {
                    Emit(plain, bold, italic, elements);
                    Parse(text[(i + 2)..strongEnd], true, italic, elements);
                    i = strongEnd + 2;
                    continue;
                }

                if ((c == '*' || (c == '_' && (i == 0 || !char.IsLetterOrDigit(text[i - 1])))) && i + 1 < text.Length && !char.IsWhiteSpace(text[i + 1]) &&
                    Closing(text, i + 1, c.ToString()) is var emEnd and > 0 && (c == '*' || emEnd + 1 >= text.Length || !char.IsLetterOrDigit(text[emEnd + 1])))
                {
                    Emit(plain, bold, italic, elements);
                    Parse(text[(i + 1)..emEnd], bold, true, elements);
                    i = emEnd + 1;
                    continue;
                }

                if (c == '[' && Link().Match(text, i) is { Success: true } link && link.Index == i)
                {
                    Emit(plain, bold, italic, elements);
                    AddLink(link.Groups[1].Value, link.Groups[2].Value.Trim(), bold, italic, elements);
                    i += link.Length;
                    continue;
                }

                plain.Append(c);
                i++;
            }

            Emit(plain, bold, italic, elements);
        }

        private void AddLink(string label, string address, bool bold, bool italic, List<OpenXmlElement> elements)
        {
            if (Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" or "mailto")
            {
                var relation = main.AddHyperlinkRelationship(uri, true);
                var properties = Properties(bold, italic, code: false);
                properties.RunStyle = new RunStyle { Val = "Hyperlink" };
                elements.Add(new Hyperlink(TextRun(label.Length > 0 ? label : address, properties)) { Id = relation.Id, History = true });
                return;
            }

            // Et link uden en adresse, Word kan åbne (fx en relativ sti): teksten og adressen i parentes.
            Parse(label, bold, italic, elements);
            if (address.Length > 0)
            {
                elements.Add(TextRun($" ({address})", Properties(bold, italic, code: false)));
            }
        }

        private static void Emit(StringBuilder plain, bool bold, bool italic, List<OpenXmlElement> elements)
        {
            if (plain.Length > 0)
            {
                elements.Add(TextRun(plain.ToString(), Properties(bold, italic, code: false)));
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
    }

    private static Paragraph Paragraph(string? style, params OpenXmlElement[] content)
    {
        var paragraph = new Paragraph();
        if (style is not null)
        {
            paragraph.Append(new ParagraphProperties(new ParagraphStyleId { Val = style }));
        }

        paragraph.Append(content);
        return paragraph;
    }

    private static RunProperties Properties(bool bold, bool italic, bool code)
    {
        var properties = new RunProperties();
        if (code)
        {
            properties.RunStyle = new RunStyle { Val = "Code" };
        }

        if (bold)
        {
            properties.Bold = new Bold();
        }

        if (italic)
        {
            properties.Italic = new Italic();
        }

        return properties;
    }

    private static Run TextRun(string text, RunProperties? properties)
    {
        var run = new Run();
        if (properties is not null && properties.HasChildren)
        {
            run.Append(properties);
        }

        run.Append(new Text(Clean(text)) { Space = SpaceProcessingModeValues.Preserve });
        return run;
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

    /// <summary>Tegn, XML ikke kan rumme (kontroltegn og surrogater uden par), fjernes, så dokumentet altid kan gemmes.</summary>
    private static string Clean(string text)
    {
        if (text.All(c => XmlConvertIsValid(c)) && !text.Any(char.IsSurrogate))
        {
            return text;
        }

        var result = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                result.Append(c).Append(text[++i]);
            }
            else if (!char.IsSurrogate(c) && XmlConvertIsValid(c))
            {
                result.Append(c);
            }
        }

        return result.ToString();
    }

    private static bool XmlConvertIsValid(char c) => c is '\t' or '\n' or '\r' || (c >= 0x20 && c != '￾' && c != '￿');

    private static AbstractNum Abstract(int id, NumberFormatValues format)
    {
        var abstractNum = new AbstractNum(new MultiLevelType { Val = MultiLevelValues.HybridMultilevel }) { AbstractNumberId = id };
        for (var level = 0; level < 9; level++)
        {
            var left = 720 + level * 360;
            var text = format == NumberFormatValues.Bullet ? Bullets[level % Bullets.Length] : $"%{level + 1}.";
            var levelFormat = format == NumberFormatValues.Bullet ? NumberFormatValues.Bullet
                : (level % 3) switch { 0 => NumberFormatValues.Decimal, 1 => NumberFormatValues.LowerLetter, _ => NumberFormatValues.LowerRoman };
            var item = new Level(
                new StartNumberingValue { Val = 1 },
                new NumberingFormat { Val = levelFormat },
                new LevelText { Val = text },
                new LevelJustification { Val = LevelJustificationValues.Left },
                new PreviousParagraphProperties(new Indentation { Left = left.ToString(), Hanging = "360" })) { LevelIndex = level };
            if (format == NumberFormatValues.Bullet)
            {
                item.Append(new NumberingSymbolRunProperties(new RunFonts { Ascii = Font, HighAnsi = Font, Hint = FontTypeHintValues.Default }));
            }

            abstractNum.Append(item);
        }

        return abstractNum;
    }

    /// <summary>Typograferne med Words egne id'er og navne (Heading1 og "heading 1"), så de også virker i et dansk Word.</summary>
    private static Styles Styles()
    {
        var styles = new Styles(new DocDefaults(
            new RunPropertiesDefault(new RunPropertiesBaseStyle(
                new RunFonts { Ascii = Font, HighAnsi = Font, ComplexScript = Font, EastAsia = Font },
                new FontSize { Val = "22" },
                new FontSizeComplexScript { Val = "22" },
                new Languages { Val = "da-DK" })),
            new ParagraphPropertiesDefault(new ParagraphPropertiesBaseStyle(
                new SpacingBetweenLines { After = "120", Line = "276", LineRule = LineSpacingRuleValues.Auto }))));
        styles.Append(new Style(new StyleName { Val = "Normal" }, new PrimaryStyle()) { Type = StyleValues.Paragraph, StyleId = "Normal", Default = true });

        int[] sizes = [32, 28, 24, 22, 22, 22];
        for (var level = 1; level <= 6; level++)
        {
            styles.Append(new Style(
                new StyleName { Val = $"heading {level}" },
                new BasedOn { Val = "Normal" },
                new NextParagraphStyle { Val = "Normal" },
                new PrimaryStyle(),
                new StyleParagraphProperties(new KeepNext(), new SpacingBetweenLines { Before = level == 1 ? "240" : "200", After = "80" },
                    new OutlineLevel { Val = level - 1 }),
                HeadingRun(level, sizes[level - 1]))
            { Type = StyleValues.Paragraph, StyleId = $"Heading{level}" });
        }

        styles.Append(new Style(new StyleName { Val = "List Paragraph" }, new BasedOn { Val = "Normal" },
            new StyleParagraphProperties(new SpacingBetweenLines { After = "60" }, new ContextualSpacing()))
        { Type = StyleValues.Paragraph, StyleId = "ListParagraph" });
        styles.Append(new Style(new StyleName { Val = "Quote" }, new BasedOn { Val = "Normal" },
            new StyleParagraphProperties(new ParagraphBorders(new LeftBorder { Val = BorderValues.Single, Size = 12, Space = 8, Color = "A0A0A0" }),
                new Indentation { Left = "567" }),
            new StyleRunProperties(new Italic(), new Color { Val = "404040" }))
        { Type = StyleValues.Paragraph, StyleId = "Quote" });
        styles.Append(new Style(new StyleName { Val = "Code Block" }, new BasedOn { Val = "Normal" },
            new StyleParagraphProperties(new Shading { Val = ShadingPatternValues.Clear, Fill = "F2F2F2", Color = "auto" },
                new SpacingBetweenLines { After = "0", Line = "240", LineRule = LineSpacingRuleValues.Auto }),
            new StyleRunProperties(new RunFonts { Ascii = CodeFont, HighAnsi = CodeFont, ComplexScript = CodeFont }, new FontSize { Val = "19" }))
        { Type = StyleValues.Paragraph, StyleId = "CodeBlock" });
        styles.Append(new Style(new StyleName { Val = "Table Text" }, new BasedOn { Val = "Normal" },
            new StyleParagraphProperties(new SpacingBetweenLines { After = "0" }))
        { Type = StyleValues.Paragraph, StyleId = "TableText" });
        styles.Append(new Style(new StyleName { Val = "Code" },
            new StyleRunProperties(new RunFonts { Ascii = CodeFont, HighAnsi = CodeFont, ComplexScript = CodeFont }, new FontSize { Val = "20" }))
        { Type = StyleValues.Character, StyleId = "Code" });
        styles.Append(new Style(new StyleName { Val = "Hyperlink" },
            new StyleRunProperties(new Color { Val = "0563C1" }, new Underline { Val = UnderlineValues.Single }))
        { Type = StyleValues.Character, StyleId = "Hyperlink" });
        return styles;
    }

    /// <summary>Overskrifterne: fede, og fra niveau 4 også kursive. Elementerne står i skemaets rækkefølge (b, i, color, sz).</summary>
    private static StyleRunProperties HeadingRun(int level, int size)
    {
        var properties = new StyleRunProperties(new Bold());
        if (level >= 4)
        {
            properties.Append(new Italic());
        }

        properties.Append(new Color { Val = level <= 2 ? "1F3864" : "2F5496" }, new FontSize { Val = size.ToString() },
            new FontSizeComplexScript { Val = size.ToString() });
        return properties;
    }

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
