using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace api.Extensions;

/// <summary>
/// Markdown som et Word-dokument (DOCX, step 25): referater og Markdown-dokumenter som leverancerne. Overskrifter (# til ######) får Words
/// typografier Overskrift 1-6, så de står i navigationsruden. Afsnit, hårde linjeskift, punktlister og nummererede lister i flere niveauer,
/// afkrydsning ([ ] og [x]), tabeller, kodeblokke, citater, vandrette linjer, fed, kursiv, kode og links (http, https og mailto som rigtige
/// links). Alt andet bliver almindelig tekst. Markdown læses af <see cref="MarkdownReader"/> (step 55). Sproget er dansk, så Word
/// stavekontrollerer på dansk. Ren hjælper.
/// </summary>
public static class MarkdownDocxWriter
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
                document.PackageProperties.Title = title.Trim().ToXmlSafe();
            }

            document.PackageProperties.Language = "da-DK";
        }

        return stream.ToArray();
    }

    /// <summary>Bygger dokumentets krop af blokkene fra <see cref="MarkdownReader"/>.</summary>
    private sealed class Builder(MainDocumentPart main, Numbering numbering, Body body)
    {
        private int _numberedLists;

        public void Add(string markdown)
        {
            foreach (var block in MarkdownReader.Read(markdown))
            {
                switch (block.Kind)
                {
                    case MarkdownBlockKind.Heading:
                        body.Append(Paragraph($"Heading{block.Level}", Inline(block.Text)));
                        break;
                    case MarkdownBlockKind.Paragraph:
                        AddParagraph(block.Lines);
                        break;
                    case MarkdownBlockKind.CodeBlock:
                        foreach (var line in block.CodeLines)
                        {
                            body.Append(Paragraph("CodeBlock", [TextRun(line, null)]));
                        }

                        break;
                    case MarkdownBlockKind.Rule:
                        body.Append(new Paragraph(new ParagraphProperties(new ParagraphBorders(
                            new BottomBorder { Val = BorderValues.Single, Size = 6, Space = 1, Color = "A0A0A0" }))));
                        break;
                    case MarkdownBlockKind.Table:
                        AddTable(block);
                        break;
                    case MarkdownBlockKind.ListItem:
                        AddListItem(block);
                        break;
                    case MarkdownBlockKind.Quote:
                        body.Append(Paragraph("Quote", Inline(block.Text)));
                        break;
                }
            }
        }

        /// <summary>Linjerne i et afsnit bliver ét afsnit med et linjeskift efter en linje med et hårdt linjeskift og ellers et mellemrum.</summary>
        private void AddParagraph(List<MarkdownLine> lines)
        {
            var paragraph = Paragraph(null);
            for (var i = 0; i < lines.Count; i++)
            {
                paragraph.Append(Inline(lines[i].Text));
                if (i < lines.Count - 1)
                {
                    paragraph.Append(lines[i].HardBreak ? new Run(new Break()) : TextRun(" ", null));
                }
            }

            body.Append(paragraph);
        }

        private void AddListItem(MarkdownBlock item)
        {
            var box = item.Checked switch { true => "☒ ", false => "☐ ", null => string.Empty };
            var number = item.ListId is { } list ? NumberedList(list) : BulletList;
            var paragraph = new Paragraph(new ParagraphProperties(new ParagraphStyleId { Val = "ListParagraph" },
                new NumberingProperties(new NumberingLevelReference { Val = item.Level }, new NumberingId { Val = number })));
            paragraph.Append(Inline((box + item.Text).Trim()));
            body.Append(paragraph);
        }

        /// <summary>Hver nummereret liste får sin egen nummerering, der begynder ved 1.</summary>
        private int NumberedList(int list)
        {
            var id = FirstNumberedList + list;
            for (; _numberedLists <= list; _numberedLists++)
            {
                numbering.Append(new NumberingInstance(new AbstractNumId { Val = 1 },
                    new LevelOverride(new StartOverrideNumberingValue { Val = 1 }) { LevelIndex = 0 }) { NumberID = FirstNumberedList + _numberedLists });
            }

            return id;
        }

        private void AddTable(MarkdownBlock block)
        {
            var columns = Math.Max(1, block.Header.Count);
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
            table.Append(Row(block.Header, columns, isHeader: true));
            foreach (var row in block.Rows)
            {
                table.Append(Row(row, columns, isHeader: false));
            }

            body.Append(table);

            // Word kræver et afsnit mellem to tabeller, og afstanden efter tabellen ligner afstanden efter et afsnit.
            body.Append(new Paragraph());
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
        private OpenXmlElement[] Inline(string text) => [.. MarkdownReader.Inline(text).Select(Element)];

        private OpenXmlElement Element(MarkdownSpan span)
        {
            if (span.Url is null)
            {
                return TextRun(span.Text, Properties(span.Bold, span.Italic, span.Code));
            }

            var relation = main.AddHyperlinkRelationship(new Uri(span.Url, UriKind.Absolute), true);
            var properties = Properties(span.Bold, span.Italic, code: false);
            properties.RunStyle = new RunStyle { Val = "Hyperlink" };
            return new Hyperlink(TextRun(span.Text, properties)) { Id = relation.Id, History = true };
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

        run.Append(new Text(text.ToXmlSafe()) { Space = SpaceProcessingModeValues.Preserve });
        return run;
    }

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
}
