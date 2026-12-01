using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace api.Extensions;

/// <summary>
/// Teksten i PDF- og Word-filer (DOCX) til søgning, RAG og Læs dokumenter (ren hjælper, step 25). PDF læses side for side med PdfPig i den
/// rækkefølge, teksten står på siden. DOCX læses med Open XML SDK som Markdown: overskrifter (typografierne Overskrift 1-6 og Heading 1-6) bliver
/// #, punkter i lister bliver "- ", og tabeller bliver rækker med | mellem cellerne, så DocumentChunker kan dele teksten ved overskrifterne.
/// Billeder og scannede sider har ingen tekst (OCR er ikke med). Højst maxChars tegn. Kalderen giver en stream, der kan søges i.
/// </summary>
public static partial class DocumentTextExtractor
{
    public const string PdfContentType = "application/pdf";
    public const string DocxContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    public static bool CanExtract(string contentType) =>
        contentType.Equals(PdfContentType, StringComparison.OrdinalIgnoreCase) || contentType.Equals(DocxContentType, StringComparison.OrdinalIgnoreCase);

    public static (string Text, bool Truncated) Extract(Stream stream, string contentType, int maxChars) =>
        contentType.Equals(PdfContentType, StringComparison.OrdinalIgnoreCase) ? ExtractPdf(stream, maxChars)
        : contentType.Equals(DocxContentType, StringComparison.OrdinalIgnoreCase) ? ExtractDocx(stream, maxChars)
        : throw new ArgumentException($"Typen {contentType} kan ikke læses som PDF eller DOCX.", nameof(contentType));

    public static (string Text, bool Truncated) ExtractPdf(Stream stream, int maxChars)
    {
        using var document = PdfDocument.Open(stream);
        var text = new StringBuilder();
        foreach (var page in document.GetPages())
        {
            var pageText = ContentOrderTextExtractor.GetText(page).Trim();
            if (pageText.Length == 0)
            {
                continue;
            }

            if (text.Length > 0)
            {
                text.Append("\n\n");
            }

            text.Append(pageText.ReplaceLineEndings("\n"));
            if (text.Length > maxChars)
            {
                break;
            }
        }

        return Limit(text, maxChars);
    }

    public static (string Text, bool Truncated) ExtractDocx(Stream stream, int maxChars)
    {
        using var document = WordprocessingDocument.Open(stream, false);
        var body = document.MainDocumentPart?.Document?.Body;
        if (body is null)
        {
            return (string.Empty, false);
        }

        var styleNames = document.MainDocumentPart!.StyleDefinitionsPart?.Styles?.Elements<Style>()
            .Where(x => x.StyleId?.Value is not null)
            .GroupBy(x => x.StyleId!.Value!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.First().StyleName?.Val?.Value ?? string.Empty, StringComparer.OrdinalIgnoreCase) ?? [];
        var text = new StringBuilder();
        foreach (var element in body.ChildElements)
        {
            switch (element)
            {
                case Paragraph paragraph:
                    AppendParagraph(text, paragraph, styleNames);
                    break;
                case Table table:
                    AppendTable(text, table);
                    break;
            }

            if (text.Length > maxChars)
            {
                break;
            }
        }

        return Limit(text, maxChars);
    }

    private static void AppendParagraph(StringBuilder text, Paragraph paragraph, IReadOnlyDictionary<string, string> styleNames)
    {
        var content = ParagraphText(paragraph);
        if (content.Length == 0)
        {
            return;
        }

        var styleId = paragraph.ParagraphProperties?.ParagraphStyleId?.Val?.Value;
        var level = HeadingLevel(styleId, styleId is null ? null : styleNames.GetValueOrDefault(styleId));
        var prefix = level > 0 ? new string('#', level) + " "
            : paragraph.ParagraphProperties?.NumberingProperties is not null ? "- "
            : string.Empty;
        text.Append(prefix).Append(level > 0 ? content.Replace('\n', ' ') : content).Append("\n\n");
    }

    private static void AppendTable(StringBuilder text, Table table)
    {
        foreach (var row in table.Elements<TableRow>())
        {
            var cells = row.Elements<TableCell>().Select(cell => string.Join(" ", cell.Elements<Paragraph>().Select(ParagraphText).Where(x => x.Length > 0))
                .Replace('\n', ' ').Replace("|", "/")).ToList();
            if (cells.Any(x => x.Length > 0))
            {
                text.Append("| ").Append(string.Join(" | ", cells)).Append(" |\n");
            }
        }

        text.Append('\n');
    }

    private static string ParagraphText(OpenXmlElement paragraph)
    {
        var builder = new StringBuilder();
        foreach (var node in paragraph.Descendants())
        {
            switch (node)
            {
                case Text value:
                    builder.Append(value.Text);
                    break;
                case TabChar:
                    builder.Append(' ');
                    break;
                case Break or CarriageReturn:
                    builder.Append('\n');
                    break;
            }
        }

        return builder.ToString().Trim();
    }

    /// <summary>Overskriftens niveau ud fra typografiens navn ("heading 2", "Overskrift 2" og "Title"), ellers 0.</summary>
    private static int HeadingLevel(string? styleId, string? styleName)
    {
        foreach (var value in new[] { styleName, styleId })
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            if (value.Equals("Title", StringComparison.OrdinalIgnoreCase) || value.Equals("Titel", StringComparison.OrdinalIgnoreCase))
            {
                return 1;
            }

            var match = HeadingName().Match(value);
            if (match.Success)
            {
                return Math.Clamp(int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), 1, 6);
            }
        }

        return 0;
    }

    private static (string Text, bool Truncated) Limit(StringBuilder text, int maxChars)
    {
        var value = text.ToString().TrimEnd();
        return value.Length > maxChars ? (value[..maxChars], true) : (value, false);
    }

    [GeneratedRegex(@"^(?:heading|overskrift)\s*([1-6])$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HeadingName();
}
