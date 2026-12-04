using System.ComponentModel;
using System.Text.Json;
using api.Data.Models;
using api.Managers.Documents.Interfaces;
using api.Tools.DocumentReading.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.DocumentReading;

/// <summary>
/// Læs dokumenter: vis en mappe, søg i teksten og læs en fil i brugerens dokumenter. Dokumenter kan indeholde indhold udefra
/// (uploadede filer, mail og net), så værktøjet regnes som indhold udefra (tools.md regel 1 og 11).
/// </summary>
public class DocumentReadingTool(IDocumentManager documents) : ITool
{
    /// <summary>Så meget af en fil returneres pr. kald. Resten læses med næste offset.</summary>
    public const int ReadChars = 6000;

    private IReadOnlyList<AIFunction>? _functions;

    public const string Title = "Læs dokumenter";

    public string Name => "documents_read";
    public string DisplayName => Title;
    public string Description => "Viser mapper og filer, søger i teksten og læser filer i dine dokumenter (Dokumenthotel, Møder og Projekter).";
    public ToolEffect Effect => ToolEffect.Read;
    public bool ReturnsExternalContent => true;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(ListFolderAsync, "list_folder",
            "Lists the folders and files in a folder of the user's documents. Paths start with one of the roots Dokumenthotel, Møder or Projekter " +
            "and use / between names, e.g. 'Dokumenthotel/Projekter'. Use an empty path to list the three roots."),
        AIFunctionFactory.Create(SearchDocumentsAsync, "search_documents",
            "Searches the text of the user's documents (all are Markdown files) and returns the best matching sections with the file path. " +
            "Use it only when the user mentions their documents, files or folders, or asks you to look in them, never on your own to find background " +
            "knowledge for an answer. Search with the important words, not a whole sentence."),
        AIFunctionFactory.Create(ReadFileAsync, "read_file",
            "Reads a Markdown file in the user's documents, e.g. 'Dokumenthotel/Noter/Møde.md'. Files the user uploaded as Word, Excel, PDF and " +
            "similar are stored as Markdown with the name ending in .md. Long files are returned in parts: call again with offset set to next_offset to read further.")
    ];

    public string? DescribeCall(string function, JsonElement arguments) => null;

    private async Task<FolderListingDto> ListFolderAsync(
        AIFunctionArguments arguments,
        [Description("The folder path, e.g. 'Dokumenthotel/Projekter'. Empty for the roots.")] string path,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        if (string.IsNullOrWhiteSpace(path))
        {
            return new FolderListingDto { Path = string.Empty, Folders = DocumentRoots.All.Select(DocumentRoots.Name).ToList() };
        }

        var folder = await documents.GetFolderByPathAsync(context.UserId, path, cancellationToken)
                     ?? throw new ToolException($"Mappen {path} findes ikke. Brug list_folder med en tom sti for at se rødderne.");
        return new FolderListingDto
        {
            Path = folder.Path,
            Folders = folder.Folders.Select(x => x.Name).ToList(),
            Files = folder.Files.Select(x => new FileEntryDto
            {
                Name = x.Name,
                SizeBytes = x.SizeBytes,
                UpdatedAt = x.ContentUpdatedAt,
                Source = x.Source.ToString().ToLowerInvariant()
            }).ToList()
        };
    }

    private async Task<SearchResultsDto> SearchDocumentsAsync(
        AIFunctionArguments arguments,
        [Description("The words to search for, e.g. 'kundeportal arkitektur'.")] string query,
        [Description("How many sections to return (1-10).")] int maxResults = 5,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var hits = await documents.SearchAsync(context.UserId, query, Math.Clamp(maxResults, 1, 10), cancellationToken);
        return new SearchResultsDto
        {
            Query = query,
            Hits = hits.Select(x => new SearchHitDto { Path = x.Path, Heading = x.Heading, Excerpt = x.Excerpt }).ToList()
        };
    }

    private async Task<FileTextDto> ReadFileAsync(
        AIFunctionArguments arguments,
        [Description("The file path, e.g. 'Dokumenthotel/Noter/Møde.md'.")] string path,
        [Description("Where to start reading (characters). 0 for the start.")] int offset = 0,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var segment = await documents.ReadTextAtPathAsync(context.UserId, path, offset, ReadChars, cancellationToken);
        if (segment is null)
        {
            throw new ToolException($"Filen {path} findes ikke eller har ingen tekst, der kan læses. Brug list_folder eller search_documents for at finde den.");
        }

        // En PDF eller DOCX fra før step 54, som endnu ikke er lavet om til Markdown (eller ikke kunne laves om), læses som tekst.
        if (segment.TotalChars == 0 && Path.GetExtension(path).ToLowerInvariant() is ".pdf" or ".docx")
        {
            throw new ToolException("Filen har ingen tekst, der kan læses. Det kan være en scannet PDF.");
        }

        return new FileTextDto
        {
            Path = segment.Path,
            Text = segment.Text,
            Offset = segment.Offset,
            TotalChars = segment.TotalChars,
            NextOffset = segment.HasMore ? segment.Offset + segment.Text.Length : null
        };
    }
}
