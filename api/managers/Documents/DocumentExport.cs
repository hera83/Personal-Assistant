using api.Extensions;
using api.Managers.Documents.Dtos;

namespace api.Managers.Documents;

/// <summary>
/// Formaterne, et Markdown-dokument kan hentes i (step 55): navnet i adressen (docx, xlsx og pdf), endelsen, indholdstypen, navnet, brugeren ser
/// (Word, Excel og PDF), og skriveren i extensions/. Ren hjælper.
/// </summary>
public static class DocumentExport
{
    /// <summary>Formaterne, som de skrives i adressen (?format=) og i værktøjet.</summary>
    public static readonly string[] Keys = ["docx", "xlsx", "pdf"];

    public static string Key(DocumentExportFormat format) => format switch
    {
        DocumentExportFormat.Docx => "docx",
        DocumentExportFormat.Xlsx => "xlsx",
        _ => "pdf"
    };

    public static string Extension(DocumentExportFormat format) => "." + Key(format);

    /// <summary>Navnet, brugeren kender formatet under.</summary>
    public static string Name(DocumentExportFormat format) => format switch
    {
        DocumentExportFormat.Docx => "Word",
        DocumentExportFormat.Xlsx => "Excel",
        _ => "PDF"
    };

    public static string ContentType(DocumentExportFormat format) => format switch
    {
        DocumentExportFormat.Docx => MarkdownDocxWriter.ContentType,
        DocumentExportFormat.Xlsx => MarkdownXlsxWriter.ContentType,
        _ => MarkdownPdfWriter.ContentType
    };

    public static byte[] Write(DocumentExportFormat format, string markdown, string title) => format switch
    {
        DocumentExportFormat.Docx => MarkdownDocxWriter.Write(markdown, title),
        DocumentExportFormat.Xlsx => MarkdownXlsxWriter.Write(markdown, title),
        _ => MarkdownPdfWriter.Write(markdown, title)
    };

    /// <summary>Formatet ud fra docx, xlsx eller pdf (også word og excel og med store bogstaver og punktum foran).</summary>
    public static bool TryParse(string? value, out DocumentExportFormat format)
    {
        format = DocumentExportFormat.Pdf;
        switch (value?.Trim().TrimStart('.').ToLowerInvariant())
        {
            case "docx" or "word":
                format = DocumentExportFormat.Docx;
                return true;
            case "xlsx" or "excel":
                format = DocumentExportFormat.Xlsx;
                return true;
            case "pdf":
                return true;
            default:
                return false;
        }
    }
}
