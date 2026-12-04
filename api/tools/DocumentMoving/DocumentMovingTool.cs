using System.ComponentModel;
using System.Text.Json;
using api.Managers.Documents.Dtos;
using api.Managers.Documents.Interfaces;
using api.Tools.DocumentMoving.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.DocumentMoving;

/// <summary>Flyt og omdøb dokumenter: filer og mapper i brugerens dokumenter. Mappen, der flyttes til, skal findes.</summary>
public class DocumentMovingTool(IDocumentManager documents) : ITool
{
    private IReadOnlyList<AIFunction>? _functions;

    public string Name => "documents_move";
    public string DisplayName => "Flyt og omdøb dokumenter";
    public string Description => "Flytter og omdøber filer og mapper i dine dokumenter.";
    public ToolEffect Effect => ToolEffect.Change;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(MoveFileAsync, "move_file",
            "Renames or moves a file in the user's documents, e.g. from 'Dokumenthotel/Noter/Møde.md' to 'Dokumenthotel/Arkiv/Møde 24-11.md'. " +
            "The target folder must exist. The extension cannot change: a Markdown file keeps .md."),
        AIFunctionFactory.Create(MoveFolderAsync, "move_folder",
            "Renames or moves a folder with everything in it, e.g. from 'Dokumenthotel/Kunder' to 'Projekter/Kunder'. The target parent folder must exist. " +
            "The roots Dokumenthotel, Møder and Projekter cannot be moved.")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        if (arguments.ValueKind != JsonValueKind.Object || !arguments.TryGetProperty("path", out var path) || !arguments.TryGetProperty("newPath", out var newPath))
        {
            return null;
        }

        return function == "move_folder"
            ? $"Flyt eller omdøb mappen {path.GetString()} til {newPath.GetString()}"
            : $"Flyt eller omdøb filen {path.GetString()} til {newPath.GetString()}";
    }

    private async Task<DocumentChangeDto> MoveFileAsync(
        AIFunctionArguments arguments,
        [Description("The current file path.")] string path,
        [Description("The new file path including the name.")] string newPath,
        CancellationToken cancellationToken = default)
    {
        var result = await documents.MoveFileAtPathAsync(ToolContext.From(arguments).UserId, path, newPath, cancellationToken);
        return Done(result, "Filen er flyttet.");
    }

    private async Task<DocumentChangeDto> MoveFolderAsync(
        AIFunctionArguments arguments,
        [Description("The current folder path.")] string path,
        [Description("The new folder path including the name.")] string newPath,
        CancellationToken cancellationToken = default)
    {
        var result = await documents.MoveFolderAtPathAsync(ToolContext.From(arguments).UserId, path, newPath, cancellationToken);
        return Done(result, "Mappen er flyttet.");
    }

    private static DocumentChangeDto Done<T>(DocumentResultDto<T> result, string message) =>
        result.IsSuccess ? new DocumentChangeDto { Path = result.Path ?? string.Empty, Message = message } : throw new ToolException(result.Error ?? "Det lykkedes ikke.");
}
