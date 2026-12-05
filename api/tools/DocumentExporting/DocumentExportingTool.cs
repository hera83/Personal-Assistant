using System.ComponentModel;
using System.Text.Json;
using api.Managers.Documents;
using api.Managers.Documents.Interfaces;
using api.Tools.DocumentExporting.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.DocumentExporting;

/// <summary>
/// Eksportér dokument (step 55): giver et link, hvor brugeren kan hente et Markdown-dokument som Word, Excel eller PDF. Dokumenterne er altid
/// Markdown, så filen laves først, når linket åbnes (GET /Documents/Export/&lt;id&gt;?format=), og den gemmes ikke. Værktøjet ændrer intet og
/// giver ikke indhold udefra (kun stien og linket), så det er Read.
/// </summary>
public class DocumentExportingTool(IDocumentManager documents) : ITool
{
    public const string Title = "Eksportér dokument";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => "documents_export";
    public string DisplayName => Title;
    public string Description => "Giver et link, hvor du kan hente et dokument som Word, Excel eller PDF. Filen gemmes ikke i dokumenterne.";
    public ToolEffect Effect => ToolEffect.Read;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(ExportDocumentAsync, "export_document",
            "Makes a document in the user's documents available as a Word (docx), Excel (xlsx) or PDF (pdf) file and returns a link to download it. " +
            "Documents are always Markdown (.md). The Word, Excel or PDF file is made from the Markdown document when the link is opened and is never " +
            "saved in the documents, and the document itself is not changed. To give the user something new as Word, Excel or PDF, save it as a " +
            "Markdown document first and then call this function with its path. Excel gets the tables in the document, one sheet per table. " +
            "Write markdownLink from the result in your answer as it is. A file only exists when this function has answered: never say that a " +
            "Word, Excel or PDF file is ready, and never promise one, without calling it.")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        if (arguments.ValueKind != JsonValueKind.Object || !arguments.TryGetProperty("path", out var path) || path.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var format = arguments.TryGetProperty("format", out var value) && value.ValueKind == JsonValueKind.String &&
            DocumentExport.TryParse(value.GetString(), out var parsed)
                ? DocumentExport.Name(parsed)
                : null;
        return format is null ? $"Eksportér {path.GetString()}" : $"Eksportér {path.GetString()} som {format}";
    }

    private async Task<DocumentExportLinkDto> ExportDocumentAsync(
        AIFunctionArguments arguments,
        [Description("The path of the Markdown document, e.g. 'Dokumenthotel/Rapporter/Rapport.md', or just its name as the user said it. The result has the real path.")] string path,
        [Description("The format: docx (Word), xlsx (Excel) or pdf.")] string format,
        CancellationToken cancellationToken = default)
    {
        if (!DocumentExport.TryParse(format, out var exportFormat))
        {
            throw new ToolException("Formatet skal være docx (Word), xlsx (Excel) eller pdf.");
        }

        var result = await documents.GetExportTargetAtPathAsync(ToolContext.From(arguments).UserId, path, exportFormat, cancellationToken);
        if (!result.IsSuccess)
        {
            throw new ToolException(result.Error ?? "Det lykkedes ikke.");
        }

        var target = result.Value!;
        var key = DocumentExport.Key(exportFormat);
        var link = $"/Documents/Export/{target.FileId}?format={key}";
        var markdownLink = $"[{EscapeLabel(target.FileName)}]({link})";
        var documentPath = result.Path ?? path;
        return new DocumentExportLinkDto
        {
            Path = documentPath,
            Format = key,
            FileName = target.FileName,
            Link = link,
            MarkdownLink = markdownLink,
            Message = $"{DocumentExport.Name(exportFormat)}-filen {target.FileName} er klar. Giv brugeren linket {markdownLink}. " +
                $"Filen laves, når brugeren åbner linket, og gemmes ikke i dokumenterne. Dokumentet {documentPath} er uændret."
        };
    }

    /// <summary>Firkantede parenteser og backslash i navnet ville ødelægge Markdown-linket.</summary>
    private static string EscapeLabel(string text) =>
        text.Replace("\\", "\\\\").Replace("[", "\\[").Replace("]", "\\]");
}
