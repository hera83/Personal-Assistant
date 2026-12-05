using System.ComponentModel;
using System.Text.Json;
using api.Data.Models;
using api.Managers.Documents.Dtos;
using api.Managers.Documents.Interfaces;
using api.Repositories.DocumentFolders;
using api.Tools.DocumentWriting.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.DocumentWriting;

/// <summary>
/// Opret og ret dokumenter: opret mapper og Markdown-filer og ret Markdown-filer (hele indholdet eller en del). Alle filer i dokumenterne er
/// Markdown (.md, step 54), så en anden endelse giver en fejl. Det tidligere indhold gemmes som en version, så en rettelse kan fortrydes.
/// Filerne får kilden "lavet af assistenten". Step 63: en sti, der er næsten rigtig, rettes (roden, en mappe, der findes med et navn skrevet lidt
/// anderledes, og endelsen .md), og svaret og bekræftelseskortet siger, hvilken sti der blev brugt.
/// </summary>
public class DocumentWritingTool(IDocumentManager documents) : ITool
{
    public const string Title = "Opret og ret dokumenter";

    private IReadOnlyList<AIFunction>? _functions;

    public const string ToolName = "documents_write";

    /// <summary>Funktionen, der gemmer en fil. Samtalen kører den også, når modellen skrev filen som tekst i en opgave om at gemme (step 65).</summary>
    public const string CreateFileFunction = "create_file";

    /// <summary>Funktionen, der retter en fil. Samtalen ser efter den, når den afgør, om et dokument er gemt i svaret (step 65).</summary>
    public const string EditFileFunction = "edit_file";

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Opretter mapper og Markdown-filer og retter Markdown-filer i dine dokumenter. Det tidligere indhold gemmes som en version.";
    public ToolEffect Effect => ToolEffect.Change;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(CreateFolderAsync, "create_folder",
            "Creates a folder in the user's documents, e.g. 'Dokumenthotel/Projekter/Kundeportal'. Missing parent folders are created too. " +
            "The path should start with Dokumenthotel, Møder or Projekter; without one of them the folder is put in Dokumenthotel. " +
            "An existing folder with almost the same name is used instead of a new one. " +
            "The result has the full path, where it is and a link: tell the user the path from the result."),
        AIFunctionFactory.Create(CreateFileAsync, CreateFileFunction,
            "Saves a Markdown file in the user's documents, where the user can see it under Dokumenter, e.g. 'Dokumenthotel/Noter/Møde.md'. " +
            "All files in the documents are Markdown: the name should end with .md, also for tables and lists (write them as Markdown tables); " +
            ".md is added when the name has no extension, and .txt or .docx becomes .md. " +
            "The path should start with Dokumenthotel, Møder or Projekter; without one of them the file is saved in Dokumenthotel. " +
            "Without another agreement, put a report in 'Dokumenthotel/Rapporter/'. " +
            "Missing folders are created too, and an existing folder with almost the same name is used. " +
            "Write the real content yourself from the conversation and what you know, never placeholders like '[Indsæt punkt 1 her]'. " +
            "A file is only saved by calling this function. The result has the full path, where it is and a link: tell the user the path " +
            "from the result (it may differ a little from the one you gave), and only after you have got the result."),
        AIFunctionFactory.Create(EditFileAsync, EditFileFunction,
            "Changes a Markdown file in the user's documents. Either give content with the complete new text, or find (text that occurs exactly once in the file) and replace. " +
            "Read the file first. The previous text is kept as a version. The result has the full path, where it is and a link: tell the user the path.")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        var path = PathOf(arguments);
        return path is null ? null : function switch
        {
            "create_folder" => $"Opret mappen {path}",
            "create_file" => $"Opret filen {path}",
            "edit_file" => $"Ret filen {path}",
            _ => null
        };
    }

    /// <summary>Bekræftelseskortet viser den sti, filen eller mappen faktisk får (step 63), fx "Opret filen Dokumenthotel/Noter/Indkøb.md".</summary>
    public async ValueTask<string?> DescribeCallAsync(string function, JsonElement arguments, ToolContext context, CancellationToken cancellationToken)
    {
        var path = PathOf(arguments);
        if (path is null || function is not ("create_folder" or "create_file"))
        {
            return DescribeCall(function, arguments);
        }

        var actual = await documents.PreviewNewPathAsync(context.UserId, path, function == "create_file", cancellationToken);
        return function == "create_file" ? $"Opret filen {actual}" : $"Opret mappen {actual}";
    }

    private static string? PathOf(JsonElement arguments) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty("path", out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private async Task<DocumentChangeDto> CreateFolderAsync(
        AIFunctionArguments arguments,
        [Description("The folder path, e.g. 'Dokumenthotel/Projekter/Kundeportal'.")] string path,
        CancellationToken cancellationToken = default)
    {
        var result = await documents.CreateFolderAtPathAsync(ToolContext.From(arguments).UserId, path, cancellationToken);
        return Done(result, result.Value?.Id, "Index", "Mappen er oprettet");
    }

    private async Task<DocumentChangeDto> CreateFileAsync(
        AIFunctionArguments arguments,
        [Description("The file path ending with .md, e.g. 'Dokumenthotel/Noter/Møde.md'.")] string path,
        [Description("The text in the file as Markdown, written in full (no placeholders).")] string content,
        CancellationToken cancellationToken = default)
    {
        var result = await documents.CreateFileAtPathAsync(ToolContext.From(arguments).UserId, path, content, DocumentSource.Assistant, cancellationToken);
        return Done(result, result.Value?.Id, "File", "Filen er gemt");
    }

    private async Task<DocumentChangeDto> EditFileAsync(
        AIFunctionArguments arguments,
        [Description("The file path, e.g. 'Dokumenthotel/Noter/Møde.md'.")] string path,
        [Description("The complete new text. Leave out when using find and replace.")] string? content = null,
        [Description("Text that occurs exactly once in the file and should be replaced.")] string? find = null,
        [Description("The text that replaces find.")] string? replace = null,
        CancellationToken cancellationToken = default)
    {
        var result = await documents.EditFileAtPathAsync(ToolContext.From(arguments).UserId, path, content, find, replace, DocumentSource.Assistant, cancellationToken);
        return Done(result, result.Value?.Id, "File", "Filen er rettet", "Det tidligere indhold er gemt som en version.");
    }

    /// <summary>
    /// Svaret til modellen (step 52): den fulde sti, roden og siden i web (action er File for en fil og Index for en mappe) og en besked, der siger,
    /// hvor brugeren kan se den under Dokumenter. Brugeren spurgte, hvor en gemt rapport var, fordi assistenten ikke kunne sige, hvor den lå.
    /// </summary>
    private static DocumentChangeDto Done<T>(DocumentResultDto<T> result, Guid? id, string action, string what, string? extra = null)
    {
        if (!result.IsSuccess)
        {
            throw new ToolException(result.Error ?? "Det lykkedes ikke.");
        }

        var path = result.Path ?? string.Empty;
        var location = DocumentPath.Split(path).FirstOrDefault() ?? string.Empty;
        return new DocumentChangeDto
        {
            Path = path,
            Location = location,
            Link = id is null ? string.Empty : $"/Documents/{action}/{id}",
            Message = $"{what}: {path}. Brugeren kan se den under Dokumenter i {location}." + (extra is null ? string.Empty : " " + extra) +
                (result.PathNote is null ? string.Empty : " " + result.PathNote),
            PathNote = result.PathNote
        };
    }
}
