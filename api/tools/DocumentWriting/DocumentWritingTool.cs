using System.ComponentModel;
using System.Text.Json;
using api.Data.Models;
using api.Managers.Documents.Dtos;
using api.Managers.Documents.Interfaces;
using api.Tools.DocumentWriting.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.DocumentWriting;

/// <summary>
/// Opret og ret dokumenter: opret mapper og tekstfiler og ret tekstfiler (hele indholdet eller en del). Det tidligere indhold gemmes
/// som en version, så en rettelse kan fortrydes. Filerne får kilden "lavet af assistenten".
/// </summary>
public class DocumentWritingTool(IDocumentManager documents) : ITool
{
    private IReadOnlyList<AIFunction>? _functions;

    public string Name => "documents_write";
    public string DisplayName => "Opret og ret dokumenter";
    public string Description => "Opretter mapper og tekstfiler og retter tekstfiler i dine dokumenter. Det tidligere indhold gemmes som en version.";
    public ToolEffect Effect => ToolEffect.Change;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(CreateFolderAsync, "create_folder",
            "Creates a folder in the user's documents, e.g. 'Dokumenthotel/Projekter/Kundeportal'. Missing parent folders are created too. " +
            "Paths start with Dokumenthotel, Møder or Projekter."),
        AIFunctionFactory.Create(CreateFileAsync, "create_file",
            "Creates a text file (.md, .txt or .csv) with the given content, e.g. 'Dokumenthotel/Noter/Møde.md'. Missing folders are created too. " +
            "Use Markdown (.md) for notes."),
        AIFunctionFactory.Create(EditFileAsync, "edit_file",
            "Changes a text file. Either give content with the complete new text, or find (text that occurs exactly once in the file) and replace. " +
            "Read the file first. The previous text is kept as a version.")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        var path = arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty("path", out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
        return path is null ? null : function switch
        {
            "create_folder" => $"Opret mappen {path}",
            "create_file" => $"Opret filen {path}",
            "edit_file" => $"Ret filen {path}",
            _ => null
        };
    }

    private async Task<DocumentChangeDto> CreateFolderAsync(
        AIFunctionArguments arguments,
        [Description("The folder path, e.g. 'Dokumenthotel/Projekter/Kundeportal'.")] string path,
        CancellationToken cancellationToken = default)
    {
        var result = await documents.CreateFolderAtPathAsync(ToolContext.From(arguments).UserId, path, cancellationToken);
        return Done(result, "Mappen er oprettet.");
    }

    private async Task<DocumentChangeDto> CreateFileAsync(
        AIFunctionArguments arguments,
        [Description("The file path with .md, .txt or .csv, e.g. 'Dokumenthotel/Noter/Møde.md'.")] string path,
        [Description("The text in the file.")] string content,
        CancellationToken cancellationToken = default)
    {
        var result = await documents.CreateFileAtPathAsync(ToolContext.From(arguments).UserId, path, content, DocumentSource.Assistant, cancellationToken);
        return Done(result, "Filen er oprettet.");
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
        return Done(result, "Filen er rettet. Det tidligere indhold er gemt som en version.");
    }

    private static DocumentChangeDto Done<T>(DocumentResultDto<T> result, string message) =>
        result.IsSuccess ? new DocumentChangeDto { Path = result.Path ?? string.Empty, Message = message } : throw new ToolException(result.Error ?? "Det lykkedes ikke.");
}
