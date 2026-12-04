using System.Globalization;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;

namespace api.Extensions;

/// <summary>
/// En Excel-fil (.xlsx) som Markdown (step 53), læst med Open XML SDK: hvert ark er en overskrift (##) med navnet og en tabel med det, der står i arket.
/// Første række med indhold er tabellens overskrift, tomme rækker og kolonner i kanten springes over, og skjulte ark kommer ikke med. Tal, datoer og
/// procenter står, som Excel viser dem (talformatet i cellen): komma som decimaltegn, punktum som tusindtalsmærke, og datoer som 2027-03-01
/// (med klokkeslæt, når cellen har et). En formel giver den værdi, Excel sidst har regnet ud. Diagrammer, billeder og kommentarer kommer ikke med og
/// står som advarsler. Ren hjælper: den læser kun den stream, den får, som skal kunne søges i.
/// </summary>
public static partial class XlsxMarkdownConverter
{
    /// <summary>Flere rækker pr. ark end det her bliver ikke læst.</summary>
    public const int MaxRows = 100_000;

    /// <summary>Flere kolonner end det her bliver ikke med.</summary>
    public const int MaxColumns = 200;

    private static readonly Dictionary<uint, string> BuiltInFormats = new()
    {
        [1] = "0", [2] = "0.00", [3] = "#,##0", [4] = "#,##0.00", [9] = "0%", [10] = "0.00%", [11] = "0.00E+00",
        [14] = "yyyy-mm-dd", [15] = "d-mmm-yy", [16] = "d-mmm", [17] = "mmm-yy", [18] = "h:mm AM/PM", [19] = "h:mm:ss AM/PM",
        [20] = "h:mm", [21] = "h:mm:ss", [22] = "yyyy-mm-dd h:mm", [37] = "#,##0", [38] = "#,##0", [39] = "#,##0.00", [40] = "#,##0.00",
        [45] = "mm:ss", [46] = "[h]:mm:ss", [47] = "mm:ss.0", [49] = "@"
    };

    public static MarkdownConversionResult ToMarkdown(Stream stream, int maxChars = int.MaxValue)
    {
        try
        {
            using var document = SpreadsheetDocument.Open(stream, false);
            return Convert(document, maxChars);
        }
        catch (Exception ex) when (ex is not (ConversionException or OperationCanceledException))
        {
            throw MarkdownText.OfficeFailure(stream, "Excel-filen", ex);
        }
    }

    private static MarkdownConversionResult Convert(SpreadsheetDocument document, int maxChars)
    {
        var workbookPart = document.WorkbookPart;
        var sheets = workbookPart?.Workbook?.Sheets?.Elements<Sheet>().ToList() ?? [];
        var writer = new MarkdownText.Writer(maxChars);
        if (workbookPart is null)
        {
            return writer.Finish();
        }

        var context = new Context(workbookPart);
        var hidden = 0;
        var images = 0;
        var charts = 0;
        var comments = false;
        var cutRows = false;
        var cutColumns = false;
        foreach (var sheet in sheets)
        {
            if (writer.IsFull)
            {
                break;
            }

            if (sheet.State?.Value == SheetStateValues.Hidden || sheet.State?.Value == SheetStateValues.VeryHidden)
            {
                hidden++;
                continue;
            }

            if (sheet.Id?.Value is not { } id || workbookPart.GetPartById(id) is not WorksheetPart part)
            {
                continue;
            }

            var table = ReadSheet(part, context, maxChars, out var sheetCutRows, out var sheetCutColumns);
            cutRows |= sheetCutRows;
            cutColumns |= sheetCutColumns;
            if (part.DrawingsPart is { } drawings)
            {
                images += drawings.ImageParts.Count();
                charts += drawings.ChartParts.Count();
            }

            comments |= part.WorksheetCommentsPart is not null;
            if (table.Count == 0)
            {
                continue;
            }

            writer.Block(MarkdownText.Heading(2, MarkdownText.Text(sheet.Name?.Value ?? "Ark")));
            writer.Block(MarkdownText.Table(table));
        }

        List<string> warnings = [];
        if (hidden > 0)
        {
            warnings.Add($"{MarkdownText.Count(hidden, "skjult ark", "skjulte ark")} blev ikke med.");
        }

        if (images > 0)
        {
            warnings.Add($"{MarkdownText.Count(images, "billede", "billeder")} blev ikke med.");
        }

        if (charts > 0)
        {
            warnings.Add($"{MarkdownText.Count(charts, "diagram", "diagrammer")} blev ikke med.");
        }

        if (comments)
        {
            warnings.Add("Kommentarerne i cellerne blev ikke med.");
        }

        if (cutRows)
        {
            warnings.Add($"Kun de første {MaxRows / 1000}.000 rækker i hvert ark kom med.");
        }

        if (cutColumns)
        {
            warnings.Add($"Kun de første {MaxColumns} kolonner kom med.");
        }

        return writer.Finish(warnings);
    }

    /// <summary>Rækkerne i et ark som Markdown-tekst i hver celle, uden tomme rækker og tomme kolonner i kanten.</summary>
    private static List<IReadOnlyList<string>> ReadSheet(WorksheetPart part, Context context, int maxChars, out bool cutRows, out bool cutColumns)
    {
        cutRows = false;
        cutColumns = false;
        var rows = new List<string?[]>();
        var size = 0;
        var nextRow = 0;
        using var reader = OpenXmlReader.Create(part);
        while (reader.Read())
        {
            if (reader.ElementType != typeof(Row) || !reader.IsStartElement)
            {
                continue;
            }

            if (reader.LoadCurrentElement() is not Row row)
            {
                continue;
            }

            nextRow = (int?)row.RowIndex?.Value ?? nextRow + 1;
            if (rows.Count >= MaxRows || size > maxChars)
            {
                cutRows = rows.Count >= MaxRows;
                break;
            }

            var cells = new string?[MaxColumns];
            var column = 0;
            var any = false;
            foreach (var cell in row.Elements<Cell>())
            {
                column = ColumnIndex(cell.CellReference?.Value) ?? column;
                if (column >= MaxColumns)
                {
                    cutColumns = true;
                    break;
                }

                var text = context.CellText(cell);
                if (text.Length > 0)
                {
                    cells[column] = MarkdownText.Inline([new MarkdownText.Piece(text)], lineStart: false);
                    size += cells[column]!.Length + 3;
                    any = true;
                }

                column++;
            }

            if (any)
            {
                rows.Add(cells);
            }
        }

        if (rows.Count == 0)
        {
            return [];
        }

        var first = rows.Min(x => Array.FindIndex(x, y => y is not null));
        var last = rows.Max(x => Array.FindLastIndex(x, y => y is not null));
        return rows.Select(x => (IReadOnlyList<string>)x[first..(last + 1)].Select(y => y ?? string.Empty).ToList()).ToList();
    }

    /// <summary>Kolonnen (fra 0) i en cellehenvisning som "B3", eller null, hvis henvisningen mangler.</summary>
    private static int? ColumnIndex(string? reference)
    {
        if (string.IsNullOrEmpty(reference))
        {
            return null;
        }

        var index = 0;
        var letters = 0;
        foreach (var c in reference)
        {
            if (c is < 'A' or > 'Z' && c is < 'a' or > 'z')
            {
                break;
            }

            index = index * 26 + (char.ToUpperInvariant(c) - 'A' + 1);
            letters++;
            if (letters > 3)
            {
                return null;
            }
        }

        return letters == 0 ? null : index - 1;
    }

    private enum Kind
    {
        General,
        Number,
        Percent,
        Date,
        Time,
        DateTime,
        Text
    }

    private sealed record NumberFormat(Kind Kind, int Decimals, bool Thousands);

    /// <summary>Det, en celles tekst afhænger af: de delte tekster, talformaterne og datosystemet.</summary>
    private sealed partial class Context
    {
        private readonly string[] _strings;
        private readonly NumberFormat[] _formats;
        private readonly bool _date1904;

        public Context(WorkbookPart workbookPart)
        {
            _date1904 = workbookPart.Workbook?.WorkbookProperties?.Date1904?.Value ?? false;
            _strings = workbookPart.SharedStringTablePart?.SharedStringTable?.Elements<SharedStringItem>().Select(SharedText).ToArray() ?? [];
            var stylesheet = workbookPart.WorkbookStylesPart?.Stylesheet;
            var custom = stylesheet?.NumberingFormats?.Elements<NumberingFormat>()
                .Where(x => x.NumberFormatId?.Value is not null)
                .GroupBy(x => x.NumberFormatId!.Value)
                .ToDictionary(x => x.Key, x => x.First().FormatCode?.Value ?? string.Empty) ?? [];
            _formats = stylesheet?.CellFormats?.Elements<CellFormat>().Select(x =>
            {
                var id = x.NumberFormatId?.Value ?? 0;
                return Describe(id, custom.GetValueOrDefault(id) ?? BuiltInFormats.GetValueOrDefault(id));
            }).ToArray() ?? [];
        }

        public string CellText(Cell cell)
        {
            var type = cell.DataType?.Value;
            if (type == CellValues.InlineString)
            {
                return cell.InlineString?.InnerText.Trim() ?? string.Empty;
            }

            var value = cell.CellValue?.Text;
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            if (type == CellValues.SharedString)
            {
                return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var index) && index < _strings.Length
                    ? _strings[index].Trim()
                    : string.Empty;
            }

            if (type == CellValues.Boolean)
            {
                return value == "1" ? "Sandt" : "Falsk";
            }

            if (type == CellValues.String || type == CellValues.Error || type == CellValues.Date)
            {
                return value.Trim();
            }

            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || double.IsNaN(number) || double.IsInfinity(number))
            {
                return value.Trim();
            }

            var style = (int?)cell.StyleIndex?.Value ?? 0;
            return Format(number, style < _formats.Length ? _formats[style] : new NumberFormat(Kind.General, 0, false));
        }

        private string Format(double number, NumberFormat format)
        {
            switch (format.Kind)
            {
                case Kind.Date or Kind.Time or Kind.DateTime:
                    return Date(number, format.Kind);
                case Kind.Text:
                    return General(number);
                case Kind.Percent:
                    return Fixed(number * 100, format.Decimals, format.Thousands) + "%";
                case Kind.Number:
                    return Fixed(number, format.Decimals, format.Thousands);
                default:
                    return General(number);
            }
        }

        private string Date(double number, Kind kind)
        {
            try
            {
                var serial = _date1904 ? number + 1462 : number;
                var date = DateTime.FromOADate(serial);
                var time = date.Second == 0 ? date.ToString("HH:mm", CultureInfo.InvariantCulture) : date.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
                return kind switch
                {
                    Kind.Time => time,
                    Kind.Date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    _ => date.TimeOfDay == TimeSpan.Zero
                        ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                        : date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " " + time
                };
            }
            catch (ArgumentException)
            {
                return General(number);
            }
        }

        private static string General(double number) =>
            number.ToString("G15", CultureInfo.InvariantCulture).Replace('.', ',');

        private static string Fixed(double number, int decimals, bool thousands)
        {
            var rounded = Math.Round(number, Math.Clamp(decimals, 0, 15), MidpointRounding.AwayFromZero);
            if (rounded == 0)
            {
                rounded = 0;
            }

            var text = rounded.ToString((thousands ? "N" : "F") + Math.Clamp(decimals, 0, 15), CultureInfo.InvariantCulture);
            return text.Replace(',', '\u0001').Replace('.', ',').Replace('\u0001', '.');
        }

        private static string SharedText(SharedStringItem item) =>
            string.Concat(item.Elements<Text>().Select(x => x.Text)) +
            string.Concat(item.Elements<Run>().SelectMany(x => x.Elements<Text>()).Select(x => x.Text));

        private static NumberFormat Describe(uint id, string? code)
        {
            if (id == 0 || string.IsNullOrWhiteSpace(code))
            {
                return new NumberFormat(Kind.General, 0, false);
            }

            if (id == 49)
            {
                return new NumberFormat(Kind.Text, 0, false);
            }

            // Kun første del (positive tal), uden tekst i citationstegn, farver, betingelser og tegn med \ foran.
            var section = Sections().Split(code)[0];
            var plain = Quoted().Replace(section, string.Empty);
            plain = Escaped().Replace(plain, string.Empty);
            var elapsed = plain.Contains("[h", StringComparison.OrdinalIgnoreCase) || plain.Contains("[m", StringComparison.OrdinalIgnoreCase) ||
                          plain.Contains("[s", StringComparison.OrdinalIgnoreCase);
            plain = Brackets().Replace(plain, string.Empty);
            if (plain.Contains("general", StringComparison.OrdinalIgnoreCase))
            {
                return new NumberFormat(Kind.General, 0, false);
            }

            var hasPlaceholders = plain.AsSpan().IndexOfAny('0', '#', '?') >= 0;
            if (!hasPlaceholders && DateTokens().IsMatch(plain) || elapsed)
            {
                var hasDate = plain.Contains('y', StringComparison.OrdinalIgnoreCase) || plain.Contains('d', StringComparison.OrdinalIgnoreCase);
                var hasTime = plain.Contains('h', StringComparison.OrdinalIgnoreCase) || plain.Contains('s', StringComparison.OrdinalIgnoreCase) || elapsed;
                return new NumberFormat(hasDate && hasTime ? Kind.DateTime : hasDate ? Kind.Date : hasTime ? Kind.Time : Kind.Date, 0, false);
            }

            var point = plain.IndexOf('.');
            var decimals = 0;
            if (point >= 0)
            {
                foreach (var c in plain[(point + 1)..])
                {
                    if (c is '0' or '#' or '?')
                    {
                        decimals++;
                    }
                    else
                    {
                        break;
                    }
                }
            }

            var scientific = plain.Contains("E+", StringComparison.OrdinalIgnoreCase) || plain.Contains("E-", StringComparison.OrdinalIgnoreCase);
            if (scientific)
            {
                return new NumberFormat(Kind.General, 0, false);
            }

            var thousands = ThousandsMark().IsMatch(plain);
            return new NumberFormat(plain.Contains('%') ? Kind.Percent : Kind.Number, decimals, thousands);
        }

        [GeneratedRegex(@";(?=(?:[^""]*""[^""]*"")*[^""]*$)")]
        private static partial Regex Sections();

        [GeneratedRegex(@"""[^""]*""")]
        private static partial Regex Quoted();

        [GeneratedRegex(@"\\.|_.|\*.")]
        private static partial Regex Escaped();

        [GeneratedRegex(@"\[[^\]]*\]")]
        private static partial Regex Brackets();

        [GeneratedRegex(@"[ymdhs]", RegexOptions.IgnoreCase)]
        private static partial Regex DateTokens();

        [GeneratedRegex(@"[#0?],[#0?]")]
        private static partial Regex ThousandsMark();
    }
}
