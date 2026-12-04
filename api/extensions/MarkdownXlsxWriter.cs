using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;

namespace api.Extensions;

/// <summary>
/// Markdown som et Excel-regneark (XLSX, step 55). Hver tabel bliver et ark, der hedder som den nærmeste overskrift over tabellen (ellers
/// "Tabel"), med højst 31 tegn, uden de tegn, Excel ikke tillader, og med (2), (3) … efter navnet, når to ark ville hedde det samme. Første række er
/// overskriften med fed skrift og fastfrosset, og kolonnerne er så brede som teksten (8-60 tegn). En kolonne, hvor alle udfyldte celler er tal,
/// procenter eller datoer, gemmes som tal, procenter eller datoer (dansk skrivemåde som 1.234,5 og 12 % og 1-12-2027 og 1. december 2027). Teksten
/// uden for tabellerne står på arket "Tekst" (sidst), og et dokument uden tabeller giver kun det ark. Ren hjælper.
/// </summary>
public static partial class MarkdownXlsxWriter
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>Arket med teksten uden for tabellerne.</summary>
    public const string TextSheet = "Tekst";

    /// <summary>Navnet på et tabelark, når der ikke er en overskrift over tabellen.</summary>
    public const string DefaultTableSheet = "Tabel";

    private const int MaxSheetName = 31;
    private const int MaxCellChars = 32_000;
    private const int MaxColumns = 16_384;
    private const int MinColumnWidth = 8;
    private const int MaxColumnWidth = 60;
    private const int TextColumnWidth = 100;

    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    private static readonly string[] DateFormats =
    [
        "yyyy-MM-dd", "d'.'M'.'yyyy", "d'-'M'-'yyyy", "d'/'M'/'yyyy", "d'. 'MMMM yyyy", "d'. 'MMM yyyy", "d'. 'MMM'. 'yyyy", "d MMMM yyyy"
    ];

    private static readonly string[] DateTimeFormats =
    [
        "yyyy-MM-dd HH':'mm", "yyyy-MM-dd HH':'mm':'ss", "yyyy-MM-dd'T'HH':'mm", "yyyy-MM-dd'T'HH':'mm':'ss",
        "d'.'M'.'yyyy HH':'mm", "d'-'M'-'yyyy HH':'mm", "d'/'M'/'yyyy HH':'mm", "d'. 'MMMM yyyy HH':'mm", "d'. 'MMMM yyyy 'kl. 'HH':'mm",
        "d'. 'MMMM yyyy 'kl. 'HH'.'mm", "d'.'M'.'yyyy 'kl. 'HH'.'mm", "d'-'M'-'yyyy 'kl. 'HH'.'mm"
    ];

    /// <summary>Regnearket som bytes. title bliver dokumentets titel i egenskaberne (fx filnavnet uden endelse).</summary>
    public static byte[] Write(string markdown, string? title = null)
    {
        var blocks = MarkdownReader.Read(markdown);
        var tables = blocks.Where(x => x.Kind == MarkdownBlockKind.Table).ToList();
        var hasText = tables.Count == 0 || blocks.Any(x => x.Kind is not (MarkdownBlockKind.Table or MarkdownBlockKind.Heading));

        // Arkenes navne. "Tekst" er reserveret, når arket findes, og "History" er reserveret af Excel.
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "History" };
        if (hasText)
        {
            used.Add(TextSheet);
        }

        var names = new Dictionary<MarkdownBlock, string>();
        string? heading = null;
        foreach (var block in blocks)
        {
            if (block.Kind == MarkdownBlockKind.Heading)
            {
                heading = MarkdownReader.PlainText(block.Text);
            }
            else if (block.Kind == MarkdownBlockKind.Table)
            {
                names[block] = UniqueName(SheetName(heading), used);
            }
        }

        using var stream = new MemoryStream();
        using (var document = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook))
        {
            var workbookPart = document.AddWorkbookPart();
            var strings = new SharedStrings();
            var styles = new StyleSheet();
            var sheets = new Sheets();

            foreach (var table in tables)
            {
                var worksheetPart = workbookPart.AddNewPart<WorksheetPart>();
                worksheetPart.Worksheet = TableSheetContent(table, strings, styles, selected: sheets.ChildElements.Count == 0);
                sheets.Append(new Sheet { Name = names[table], SheetId = (uint)sheets.ChildElements.Count + 1, Id = workbookPart.GetIdOfPart(worksheetPart) });
            }

            if (hasText)
            {
                var worksheetPart = workbookPart.AddNewPart<WorksheetPart>();
                worksheetPart.Worksheet = TextSheetContent(blocks, names, strings, styles, selected: sheets.ChildElements.Count == 0);
                sheets.Append(new Sheet { Name = TextSheet, SheetId = (uint)sheets.ChildElements.Count + 1, Id = workbookPart.GetIdOfPart(worksheetPart) });
            }

            workbookPart.AddNewPart<WorkbookStylesPart>().Stylesheet = styles.Build();
            workbookPart.AddNewPart<SharedStringTablePart>().SharedStringTable = strings.Build();
            workbookPart.Workbook = new Workbook(new BookViews(new WorkbookView()), sheets);

            if (!string.IsNullOrWhiteSpace(title))
            {
                document.PackageProperties.Title = title.Trim().ToXmlSafe();
            }

            document.PackageProperties.Language = "da-DK";
        }

        return stream.ToArray();
    }

    /// <summary>Arkets navn ud fra overskriften: uden \ / ? * [ ] :, uden ' først og sidst og højst 31 tegn. Uden overskrift "Tabel".</summary>
    public static string SheetName(string? heading)
    {
        var name = new string((heading ?? string.Empty).ToXmlSafe().Where(c => !"\\/?*[]:".Contains(c) && !char.IsControl(c)).ToArray());
        name = string.Join(' ', name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).Trim('\'', ' ');
        name = name.Truncate(MaxSheetName).Trim('\'', ' ');
        return name.Length == 0 ? DefaultTableSheet : name;
    }

    private static string UniqueName(string name, HashSet<string> used)
    {
        var candidate = name;
        for (var n = 2; !used.Add(candidate); n++)
        {
            var suffix = $" ({n})";
            candidate = name.Truncate(MaxSheetName - suffix.Length).TrimEnd('\'', ' ') + suffix;
        }

        return candidate;
    }

    private static Worksheet TableSheetContent(MarkdownBlock table, SharedStrings strings, StyleSheet styles, bool selected)
    {
        var columns = Math.Min(Math.Max(1, table.Header.Count), MaxColumns);
        var header = Enumerable.Range(0, columns).Select(c => Plain(c < table.Header.Count ? table.Header[c] : string.Empty)).ToArray();
        var rows = table.Rows.Select(row => Enumerable.Range(0, columns).Select(c => Plain(c < row.Count ? row[c] : string.Empty)).ToArray()).ToList();
        var kinds = Enumerable.Range(0, columns).Select(c => ColumnKind(rows.Select(x => x[c]))).ToArray();

        var data = new SheetData();
        var headerStyle = styles.Index(new CellStyle(Font: FontKind.Bold, Fill: true, Border: true, Wrap: true));
        data.Append(Row(1, header.Select((text, c) => TextCell(c, 1, text, headerStyle, strings))));
        for (var r = 0; r < rows.Count; r++)
        {
            var rowIndex = (uint)(r + 2);
            var cells = new List<Cell>();
            for (var c = 0; c < columns; c++)
            {
                if (rows[r][c].Length == 0)
                {
                    continue;
                }

                cells.Add(kinds[c] is { } kind && Parse(rows[r][c], kind.Kind) is { } value
                    ? NumberCell(c, rowIndex, value, styles.Index(new CellStyle(Border: true, NumberFormat: kind.Format)))
                    : TextCell(c, rowIndex, rows[r][c], styles.Index(new CellStyle(Border: true, Wrap: true)), strings));
            }

            data.Append(Row(rowIndex, cells));
        }

        var widths = new Columns();
        for (var c = 0; c < columns; c++)
        {
            var longest = rows.Select(x => x[c].Length).Append(header[c].Length + 1).Max();
            widths.Append(new Column { Min = (uint)c + 1, Max = (uint)c + 1, Width = Math.Clamp(longest + 2, MinColumnWidth, MaxColumnWidth), CustomWidth = true });
        }

        // Overskriftsrækken står fast, når man ruller.
        var view = new SheetView(
            new Pane { VerticalSplit = 1, TopLeftCell = "A2", ActivePane = PaneValues.BottomLeft, State = PaneStateValues.Frozen },
            new Selection { Pane = PaneValues.BottomLeft, ActiveCell = "A2", SequenceOfReferences = new ListValue<StringValue> { InnerText = "A2" } })
        { WorkbookViewId = 0, TabSelected = selected };
        return new Worksheet(new SheetViews(view), widths, data);
    }

    private static Worksheet TextSheetContent(List<MarkdownBlock> blocks, Dictionary<MarkdownBlock, string> names, SharedStrings strings, StyleSheet styles,
        bool selected)
    {
        var data = new SheetData();
        uint row = 0;

        void Add(string text, CellStyle style)
        {
            foreach (var part in Split(text))
            {
                row++;
                if (part.Length > 0)
                {
                    data.Append(Row(row, [TextCell(0, row, part, styles.Index(style), strings)]));
                }
            }
        }

        foreach (var block in blocks)
        {
            switch (block.Kind)
            {
                case MarkdownBlockKind.Heading:
                    if (row > 0)
                    {
                        row++;
                    }

                    Add(Plain(block.Text), new CellStyle(Font: block.Level switch { 1 => FontKind.Heading1, 2 => FontKind.Heading2, _ => FontKind.Bold }));
                    break;
                case MarkdownBlockKind.Paragraph:
                    var paragraph = new StringBuilder();
                    for (var i = 0; i < block.Lines.Count; i++)
                    {
                        paragraph.Append(Plain(block.Lines[i].Text));
                        if (i < block.Lines.Count - 1)
                        {
                            paragraph.Append(block.Lines[i].HardBreak ? '\n' : ' ');
                        }
                    }

                    Add(paragraph.ToString(), new CellStyle(Wrap: true));
                    break;
                case MarkdownBlockKind.ListItem:
                    var box = block.Checked switch { true => "☒ ", false => "☐ ", null => string.Empty };
                    Add($"{MarkdownReader.Marker(block)} {box}{Plain(block.Text.Trim())}", new CellStyle(Wrap: true, Indent: block.Level + 1));
                    break;
                case MarkdownBlockKind.Quote:
                    Add(Plain(block.Text), new CellStyle(Font: FontKind.Italic, Wrap: true, Indent: 1));
                    break;
                case MarkdownBlockKind.CodeBlock:
                    foreach (var line in block.CodeLines)
                    {
                        Add(line, new CellStyle(Font: FontKind.Code));
                    }

                    break;
                case MarkdownBlockKind.Rule:
                    row++;
                    break;
                case MarkdownBlockKind.Table:
                    Add($"Tabellen står på arket »{names[block]}«.", new CellStyle(Font: FontKind.Italic));
                    break;
            }
        }

        var view = new SheetView { WorkbookViewId = 0, TabSelected = selected };
        return new Worksheet(new SheetViews(view),
            new Columns(new Column { Min = 1, Max = 1, Width = TextColumnWidth, CustomWidth = true }), data);
    }

    /// <summary>Lang tekst deles i flere celler (en celle kan højst rumme 32.767 tegn), helst ved et mellemrum.</summary>
    private static IEnumerable<string> Split(string text)
    {
        text = text.ToXmlSafe();
        while (text.Length > MaxCellChars)
        {
            var part = text.Truncate(MaxCellChars);
            var cut = part.LastIndexOfAny([' ', '\n']);
            if (cut > MaxCellChars / 2)
            {
                part = part[..cut];
            }

            yield return part;
            text = text[part.Length..].TrimStart(' ', '\n');
        }

        yield return text;
    }

    private static string Plain(string markdown) => MarkdownReader.PlainText(markdown).ToXmlSafe();

    private static Row Row(uint index, IEnumerable<Cell> cells)
    {
        var row = new Row { RowIndex = index };
        row.Append(cells);
        return row;
    }

    private static Cell TextCell(int column, uint row, string text, uint style, SharedStrings strings) => new()
    {
        CellReference = ColumnName(column) + row,
        DataType = CellValues.SharedString,
        CellValue = new CellValue(strings.Index(text.Truncate(MaxCellChars))),
        StyleIndex = style
    };

    private static Cell NumberCell(int column, uint row, double value, uint style) => new()
    {
        CellReference = ColumnName(column) + row,
        CellValue = new CellValue(value.ToString("R", CultureInfo.InvariantCulture)),
        StyleIndex = style
    };

    /// <summary>Kolonnens navn i Excel: A, B … Z, AA, AB …</summary>
    private static string ColumnName(int index)
    {
        var name = string.Empty;
        for (var n = index + 1; n > 0; n = (n - 1) / 26)
        {
            name = (char)('A' + (n - 1) % 26) + name;
        }

        return name;
    }

    // ----- Tal, procenter og datoer -----

    private enum ValueKind
    {
        Number,
        Percent,
        Date,
        DateTime
    }

    /// <summary>Kolonnens type og talformat, når alle udfyldte celler er af samme slags, ellers null (tekst).</summary>
    private static (ValueKind Kind, string Format)? ColumnKind(IEnumerable<string> cells)
    {
        var values = cells.Where(x => x.Length > 0).ToList();
        if (values.Count == 0)
        {
            return null;
        }

        if (values.All(x => Number(x) is not null))
        {
            var numbers = values.Select(x => Number(x)!.Value).ToList();
            var decimals = numbers.Max(x => x.Decimals);
            return numbers.Any(x => x.Thousands)
                ? (ValueKind.Number, "#,##0" + (decimals > 0 ? "." + new string('0', Math.Min(decimals, 10)) : string.Empty))
                : (ValueKind.Number, "General");
        }

        if (values.All(x => Percent(x) is not null))
        {
            var decimals = values.Max(x => Percent(x)!.Value.Decimals);
            return (ValueKind.Percent, "0" + (decimals > 0 ? "." + new string('0', Math.Min(decimals, 10)) : string.Empty) + "%");
        }

        if (values.All(x => Date(x, DateFormats) is not null))
        {
            return (ValueKind.Date, "Date");
        }

        if (values.All(x => Date(x, DateFormats) is not null || Date(x, DateTimeFormats) is not null))
        {
            return (ValueKind.DateTime, "DateTime");
        }

        return null;
    }

    private static double? Parse(string text, ValueKind kind) => kind switch
    {
        ValueKind.Number => Number(text)?.Value,
        ValueKind.Percent => Percent(text)?.Value,
        _ => (Date(text, DateFormats) ?? Date(text, DateTimeFormats))?.ToOADate()
    };

    /// <summary>Et tal skrevet på dansk (1.234,5 eller 1 234,5 eller 1234,5) eller med punktum som decimaltegn (3.14). Nuller foran (fx 0042) er tekst.</summary>
    private static (double Value, int Decimals, bool Thousands)? Number(string text)
    {
        var value = text.Trim().Replace('−', '-').Replace(' ', ' ').Replace(' ', ' ');
        var negative = value.StartsWith('-');
        if (negative || value.StartsWith('+'))
        {
            value = value[1..];
        }

        string integer;
        var fraction = string.Empty;
        var thousands = false;
        if (DanishThousands().Match(value) is { Success: true } grouped)
        {
            integer = grouped.Groups[1].Value.Replace(".", string.Empty).Replace(" ", string.Empty);
            fraction = grouped.Groups[2].Value;
            thousands = true;
        }
        else if (PlainNumber().Match(value) is { Success: true } plain)
        {
            integer = plain.Groups[1].Value;
            fraction = plain.Groups[2].Value;
        }
        else
        {
            return null;
        }

        // Nuller foran (postnumre, telefonnumre, varenumre) og meget lange tal er tekst, så de ikke ændrer sig.
        if ((integer.Length > 1 && integer[0] == '0' && !thousands) || integer.Length + fraction.Length > 15)
        {
            return null;
        }

        var number = double.Parse(integer + (fraction.Length > 0 ? "." + fraction : string.Empty), CultureInfo.InvariantCulture);
        return (negative ? -number : number, fraction.Length, thousands);
    }

    private static (double Value, int Decimals)? Percent(string text)
    {
        var value = text.Trim();
        if (!value.EndsWith('%') || Number(value[..^1].TrimEnd()) is not { } number)
        {
            return null;
        }

        return (number.Value / 100, number.Decimals);
    }

    private static DateTime? Date(string text, string[] formats) =>
        DateTime.TryParseExact(text.Trim(), formats, Danish, DateTimeStyles.AllowWhiteSpaces, out var date) && date.Year is >= 1900 and <= 9999
            ? date
            : null;

    [GeneratedRegex(@"^([1-9]\d{0,2}(?:\.\d{3})+|[1-9]\d{0,2}(?: \d{3})+)(?:,(\d+))?$")]
    private static partial Regex DanishThousands();

    [GeneratedRegex(@"^(\d+)(?:[,.](\d+))?$")]
    private static partial Regex PlainNumber();

    // ----- Delte tekster og typografier -----

    /// <summary>Regnearkets delte tekster: hver tekst gemmes én gang.</summary>
    private sealed class SharedStrings
    {
        private readonly Dictionary<string, int> _index = new(StringComparer.Ordinal);
        private readonly List<string> _texts = [];

        public string Index(string text)
        {
            if (!_index.TryGetValue(text, out var index))
            {
                index = _texts.Count;
                _index[text] = index;
                _texts.Add(text);
            }

            return index.ToString(CultureInfo.InvariantCulture);
        }

        public SharedStringTable Build()
        {
            var table = new SharedStringTable { Count = (uint)_texts.Count, UniqueCount = (uint)_texts.Count };
            foreach (var text in _texts)
            {
                table.Append(new SharedStringItem(new Text(text) { Space = SpaceProcessingModeValues.Preserve }));
            }

            return table;
        }
    }

    private enum FontKind
    {
        Normal,
        Bold,
        Italic,
        Code,
        Heading1,
        Heading2
    }

    private sealed record CellStyle(FontKind Font = FontKind.Normal, bool Fill = false, bool Border = false, bool Wrap = false, int Indent = 0,
        string NumberFormat = "General");

    /// <summary>Typograferne, som arkene bruger. Hver kombination får sit eget nummer første gang, den bruges.</summary>
    private sealed class StyleSheet
    {
        private const uint FirstCustomFormat = 164;

        private readonly List<CellStyle> _styles = [new CellStyle()];
        private readonly Dictionary<string, uint> _formats = new(StringComparer.Ordinal);

        public uint Index(CellStyle style)
        {
            var index = _styles.IndexOf(style);
            if (index < 0)
            {
                index = _styles.Count;
                _styles.Add(style);
            }

            return (uint)index;
        }

        public Stylesheet Build()
        {
            var formats = new CellFormats();
            foreach (var style in _styles)
            {
                var format = new CellFormat
                {
                    NumberFormatId = FormatId(style.NumberFormat),
                    FontId = (uint)style.Font,
                    FillId = style.Fill ? 2U : 0U,
                    BorderId = style.Border ? 1U : 0U,
                    FormatId = 0,
                    ApplyNumberFormat = style.NumberFormat != "General",
                    ApplyFont = style.Font != FontKind.Normal,
                    ApplyFill = style.Fill,
                    ApplyBorder = style.Border
                };
                if (style.Wrap || style.Indent > 0 || style.Border)
                {
                    var alignment = new Alignment { Vertical = VerticalAlignmentValues.Top };
                    if (style.Wrap)
                    {
                        alignment.WrapText = true;
                    }

                    if (style.Indent > 0)
                    {
                        alignment.Indent = (uint)style.Indent;
                    }

                    format.Append(alignment);
                    format.ApplyAlignment = true;
                }

                formats.Append(format);
            }

            formats.Count = (uint)formats.ChildElements.Count;
            var stylesheet = new Stylesheet();
            if (_formats.Count > 0)
            {
                stylesheet.Append(new NumberingFormats(_formats.Select(x => new NumberingFormat { NumberFormatId = x.Value, FormatCode = x.Key }))
                    { Count = (uint)_formats.Count });
            }

            stylesheet.Append(
                new Fonts(
                    Font(bold: false, italic: false, 11, "Calibri"),
                    Font(bold: true, italic: false, 11, "Calibri"),
                    Font(bold: false, italic: true, 11, "Calibri"),
                    Font(bold: false, italic: false, 10, "Consolas"),
                    Font(bold: true, italic: false, 16, "Calibri", "FF1F3864"),
                    Font(bold: true, italic: false, 13, "Calibri", "FF1F3864")) { Count = 6 },
                new Fills(
                    new Fill(new PatternFill { PatternType = PatternValues.None }),
                    new Fill(new PatternFill { PatternType = PatternValues.Gray125 }),
                    new Fill(new PatternFill(new ForegroundColor { Rgb = "FFEDEDED" }, new BackgroundColor { Indexed = 64 }) { PatternType = PatternValues.Solid }))
                { Count = 3 },
                new Borders(
                    new Border(new LeftBorder(), new RightBorder(), new TopBorder(), new BottomBorder(), new DiagonalBorder()),
                    new Border(
                        new LeftBorder(new Color { Rgb = "FFA0A0A0" }) { Style = BorderStyleValues.Thin },
                        new RightBorder(new Color { Rgb = "FFA0A0A0" }) { Style = BorderStyleValues.Thin },
                        new TopBorder(new Color { Rgb = "FFA0A0A0" }) { Style = BorderStyleValues.Thin },
                        new BottomBorder(new Color { Rgb = "FFA0A0A0" }) { Style = BorderStyleValues.Thin },
                        new DiagonalBorder()))
                { Count = 2 },
                new CellStyleFormats(new CellFormat { NumberFormatId = 0, FontId = 0, FillId = 0, BorderId = 0 }) { Count = 1 },
                formats,
                new CellStyles(new DocumentFormat.OpenXml.Spreadsheet.CellStyle { Name = "Normal", FormatId = 0, BuiltinId = 0 }) { Count = 1 });
            return stylesheet;
        }

        /// <summary>Talformatets nummer: Excels egne for almindelige tal (0) og datoer (14 og 22), ellers et eget fra 164.</summary>
        private uint FormatId(string format)
        {
            switch (format)
            {
                case "General":
                    return 0;
                case "Date":
                    return 14;
                case "DateTime":
                    return 22;
            }

            if (!_formats.TryGetValue(format, out var id))
            {
                id = FirstCustomFormat + (uint)_formats.Count;
                _formats[format] = id;
            }

            return id;
        }

        private static Font Font(bool bold, bool italic, double size, string name, string? color = null)
        {
            var font = new Font();
            if (bold)
            {
                font.Append(new Bold());
            }

            if (italic)
            {
                font.Append(new Italic());
            }

            font.Append(new FontSize { Val = size });
            if (color is not null)
            {
                font.Append(new Color { Rgb = color });
            }

            font.Append(new FontName { Val = name });
            return font;
        }
    }
}
