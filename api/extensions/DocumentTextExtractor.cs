using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace api.Extensions;

/// <summary>
/// Teksten i PDF- og Word-filer (DOCX) til søgning, RAG og Læs dokumenter (ren hjælper, step 25). PDF læses side for side med PdfPig i den
/// rækkefølge, teksten står på siden. DOCX læses som Markdown af <see cref="DocxMarkdownConverter"/> (step 53): overskrifter, lister, tabeller med
/// skillerække og fed og kursiv, så DocumentChunker kan dele teksten ved overskrifterne.
/// Billeder og scannede sider har ingen tekst (OCR er ikke med). Højst maxChars tegn. Kalderen giver en stream, der kan søges i.
/// </summary>
public static class DocumentTextExtractor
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
        var result = DocxMarkdownConverter.ToMarkdown(stream, maxChars);
        return (result.Markdown, result.Truncated);
    }

    private static (string Text, bool Truncated) Limit(StringBuilder text, int maxChars)
    {
        var value = text.ToString().TrimEnd();
        return value.Length > maxChars ? (value[..maxChars], true) : (value, false);
    }
}
