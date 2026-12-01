using System.ComponentModel;
using System.Text.Json;
using api.Managers.Documents.Dtos;
using api.Managers.Documents.Interfaces;
using api.Tools.DocumentDeleting.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.DocumentDeleting;

/// <summary>Slet dokumenter: lægger filer og mapper i papirkurven, hvorfra brugeren kan gendanne dem.</summary>
public class DocumentDeletingTool(IDocumentManager documents) : ITool
{
    private IReadOnlyList<AIFunction>? _functions;

    public string Name => "documents_delete";
    public string DisplayName => "Slet dokumenter";
    public string Description => "Lægger filer og mapper i papirkurven. Du kan gendanne dem derfra.";
    public ToolEffect Effect => ToolEffect.Change;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(DeleteFileAsync, "delete_file",
            "Moves a file in the user's documents to the trash, e.g. 'Dokumenthotel/Noter/Gammel.md'. The user can restore it from the trash."),
        AIFunctionFactory.Create(DeleteFolderAsync, "delete_folder",
            "Moves a folder and everything in it to the trash. The user can restore it from the trash. The roots cannot be deleted.")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        var path = arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty("path", out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
        return path is null ? null : function == "delete_folder"
            ? $"Læg mappen {path} og alt i den i papirkurven"
            : $"Læg filen {path} i papirkurven";
    }

    private async Task<DocumentChangeDto> DeleteFileAsync(
        AIFunctionArguments arguments,
        [Description("The file path.")] string path,
        CancellationToken cancellationToken = default)
    {
        var result = await documents.TrashFileAtPathAsync(ToolContext.From(arguments).UserId, path, cancellationToken);
        return Done(result, "Filen er lagt i papirkurven.");
    }

    private async Task<DocumentChangeDto> DeleteFolderAsync(
        AIFunctionArguments arguments,
        [Description("The folder path.")] string path,
        CancellationToken cancellationToken = default)
    {
        var result = await documents.TrashFolderAtPathAsync(ToolContext.From(arguments).UserId, path, cancellationToken);
        return Done(result, "Mappen er lagt i papirkurven.");
    }

    private static DocumentChangeDto Done<T>(DocumentResultDto<T> result, string message) =>
        result.IsSuccess ? new DocumentChangeDto { Path = result.Path ?? string.Empty, Message = message } : throw new ToolException(result.Error ?? "Det lykkedes ikke.");
}
