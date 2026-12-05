using System.ComponentModel;
using System.Text.Json;
using api.Data.Models;
using api.Managers.Documents;
using api.Managers.Documents.Dtos;
using api.Managers.Documents.Interfaces;
using api.Tools.DocumentReading.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.DocumentReading;

/// <summary>
/// Læs dokumenter: vis en mappe eller titeltræet, find et dokument ud fra navnet, søg i teksten og læs en fil i brugerens dokumenter.
/// Dokumenter kan indeholde indhold udefra (uploadede filer, mail og net), så værktøjet regnes som indhold udefra (tools.md regel 1 og 11).
/// Step 62: find_document og read_file finder også et dokument, hvis navn er skrevet lidt forkert (DocumentLookup).
/// </summary>
public class DocumentReadingTool(IDocumentManager documents) : ITool
{
    /// <summary>Så meget af en fil returneres pr. kald. Resten læses med næste offset.</summary>
    public const int ReadChars = 6000;

    /// <summary>Titeltræet fra list_folder uden sti er højst så langt (tegn, step 62).</summary>
    public const int TreeChars = 8000;

    /// <summary>Så mange dokumenter giver find_document højst.</summary>
    public const int MaxFound = 5;

    private IReadOnlyList<AIFunction>? _functions;

    public const string Title = "Læs dokumenter";

    public const string ToolName = "documents_read";

    /// <summary>Funktionen, der læser en fil. Samtalens sidste udvej i en opgave om at finde og læse kalder den (step 65, DocumentDraft).</summary>
    public const string ReadFileFunction = "read_file";

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Viser mapper og filer, finder dokumenter ud fra navnet, søger i teksten og læser filer i dine dokumenter (Dokumenthotel, Møder og Projekter).";
    public ToolEffect Effect => ToolEffect.Read;
    public bool ReturnsExternalContent => true;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(FindDocumentAsync, "find_document",
            "Finds documents in the user's documents by their name, as the user said it, also when the name is misheard or misspelled " +
            "(e.g. 'rabarber tærte' finds 'Rabarbertærte.md', 'projekt planen for kunde portalen' finds 'Projektplan for kundeportalen.md'). " +
            "Returns the best matching documents with their full path, best first. match is exact (the same name), sure (clearly the one " +
            "the user meant: use it and say its name) or similar (only a suggestion: ask the user if it is the one). Use it whenever the " +
            "user names a document, before read_file, read_document_aloud, edit_file or export_document."),
        AIFunctionFactory.Create(ListFolderAsync, "list_folder",
            "Lists the folders and files in a folder of the user's documents. Paths start with one of the roots Dokumenthotel, Møder or Projekter " +
            "and use / between names, e.g. 'Dokumenthotel/Projekter'. Leave path out (or empty) to get the tree with all folders and document " +
            "names under the three roots: use it when the user asks which documents they have, or when you do not know where a document is."),
        AIFunctionFactory.Create(SearchDocumentsAsync, "search_documents",
            "Searches the text of the user's documents (all are Markdown files) and returns the best matching sections with the file path. " +
            "Use it only when the user mentions their documents, files or folders, or asks you to look in them, never on your own to find background " +
            "knowledge for an answer. Search with the important words, not a whole sentence. To find a document by its name, use find_document."),
        AIFunctionFactory.Create(ReadFileAsync, ReadFileFunction,
            "Reads a Markdown file in the user's documents, e.g. 'Dokumenthotel/Noter/Møde.md'. The path can also be just the name as the user " +
            "said it: a document whose name is clearly the one meant is read, and the result says which (note). Files the user uploaded as Word, " +
            "Excel, PDF and similar are stored as Markdown with the name ending in .md. Long files are returned in parts: call again with offset " +
            "set to next_offset to read further.")
    ];

    public string? DescribeCall(string function, JsonElement arguments) => null;

    private async Task<FoundDocumentsDto> FindDocumentAsync(
        AIFunctionArguments arguments,
        [Description("The document's name as the user said it, e.g. 'rabarber tærte' or 'budget 2027'. A path also works.")] string name,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var found = await documents.FindAsync(context.UserId, name, MaxFound, cancellationToken);
        var result = new FoundDocumentsDto
        {
            Query = name,
            Documents = found.Select(x => new FoundDocumentDto { Path = x.Path, Name = x.Name, Match = x.Kind.ToString().ToLowerInvariant() }).ToList()
        };

        var best = found.FirstOrDefault();
        result.Message = best switch
        {
            null => $"Intet dokument hedder eller ligner \"{name}\". Søg i teksten med search_documents, eller se alle dokumenter med list_folder uden sti.",
            { Kind: DocumentMatchKind.Exact } when found.Count(x => x.Kind == DocumentMatchKind.Exact) > 1 =>
                $"Flere dokumenter hedder \"{name}\". Spørg brugeren, hvilket af dem: \"{DocumentLookup.Question(found.Where(x => x.Kind == DocumentMatchKind.Exact).ToList())}\"",
            { Kind: DocumentMatchKind.Exact } => $"Dokumentet er {best.Path}. Brug den sti.",
            { Kind: DocumentMatchKind.Sure } => $"Intet dokument hedder præcis \"{name}\", men {best.Path} er klart det, der ligner mest. Brug den sti, og sig navnet til brugeren.",
            _ => $"Intet dokument hedder præcis \"{name}\". Spørg brugeren, om det er et af dem, der ligner: \"{DocumentLookup.Question(found)}\""
        };
        return result;
    }

    private async Task<FolderListingDto> ListFolderAsync(
        AIFunctionArguments arguments,
        [Description("The folder path, e.g. 'Dokumenthotel/Projekter'. Leave it out or empty for the tree with all folders and documents.")] string? path = null,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        if (string.IsNullOrWhiteSpace(path))
        {
            return new FolderListingDto
            {
                Path = string.Empty,
                Folders = DocumentRoots.All.Select(DocumentRoots.Name).ToList(),
                Tree = await documents.GetOverviewAsync(context.UserId, TreeChars, cancellationToken)
            };
        }

        var folder = await documents.GetFolderByPathAsync(context.UserId, path, cancellationToken)
                     ?? throw new ToolException($"Mappen {path} findes ikke. Brug list_folder uden sti for at se alle mapper og dokumenter.");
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
        [Description("The file path, e.g. 'Dokumenthotel/Noter/Møde.md', or just the document's name as the user said it.")] string path,
        [Description("Where to start reading (characters). 0 for the start.")] int offset = 0,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var read = await documents.ReadTextAtPathAsync(context.UserId, path, offset, ReadChars, cancellationToken);
        if (read.Value is not { } segment)
        {
            throw new ToolException(read.Error ?? $"Filen {path} kan ikke læses.");
        }

        // En PDF eller DOCX fra før step 54, som endnu ikke er lavet om til Markdown (eller ikke kunne laves om), læses som tekst.
        if (segment.TotalChars == 0 && Path.GetExtension(segment.Path).ToLowerInvariant() is ".pdf" or ".docx")
        {
            throw new ToolException("Filen har ingen tekst, der kan læses. Det kan være en scannet PDF.");
        }

        return new FileTextDto
        {
            Path = segment.Path,
            Text = segment.Text,
            Offset = segment.Offset,
            TotalChars = segment.TotalChars,
            NextOffset = segment.HasMore ? segment.Offset + segment.Text.Length : null,
            Note = segment.MatchedFrom is null
                ? null
                : $"Der findes ikke et dokument, der hedder præcis \"{segment.MatchedFrom}\", så {segment.Path} blev læst, fordi navnet ligner. Sig det til brugeren."
        };
    }
}
