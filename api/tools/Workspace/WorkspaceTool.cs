using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using api.Data.Models;
using api.Extensions;
using api.Managers.Workspace;
using api.Managers.Workspace.Dtos;
using api.Managers.Workspace.Interfaces;
using api.Tools.Workspace.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.Workspace;

/// <summary>
/// Arbejdsmappen (step 52): assistentens egen mappe til kladder og mellemresultater, fx en lang rapport, der skrives i flere dele, før den
/// lægges i dokumenterne. Brugeren ser den ikke, og filerne slettes efter en tid. Det, brugeren skal have, gemmes i dokumenterne (Opret og ret
/// dokumenter). Ændrer noget (Effect = Change), men intet, brugeren ser, og indholdet forlader aldrig api, så standarden er Tillad automatisk
/// (DefaultMode), og værktøjet spørger ikke efter indhold udefra (ConfirmAfterExternalContent). Brugeren kan stadig vælge Spørg altid.
/// </summary>
public class WorkspaceTool(IWorkspaceManager workspace, TimeProvider time) : ITool
{
    public const string Title = "Arbejdsmappe";
    public const string ToolName = "workspace";

    /// <summary>Så meget af en fil returneres pr. kald. Resten læses med næste offset.</summary>
    public const int ReadChars = 6000;

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Assistentens egen mappe til kladder og mellemresultater, fx en lang rapport, der skrives i flere dele. Du ser den ikke, og filerne slettes efter nogle dage.";
    public ToolEffect Effect => ToolEffect.Change;
    public ToolPermissionMode DefaultMode => ToolPermissionMode.Allow;
    public bool ReturnsExternalContent => false;
    public bool ConfirmAfterExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(SaveWorkFileAsync, "save_work_file",
            "Saves a text file in YOUR OWN workspace, for drafts and intermediate results, e.g. one part of a long report. The user cannot see the workspace, " +
            "and its files are deleted after a few days. Whatever the user should receive must be saved in the user's documents with create_file instead. " +
            "Saving a name that already exists replaces its content. The name is flat (no folders). Limits: 50 files, 1 MB per file, 20 MB in all."),
        AIFunctionFactory.Create(ReadWorkFileAsync, "read_work_file",
            "Reads a file from your own workspace. Long files are returned in parts: call again with offset set to next_offset to read further."),
        AIFunctionFactory.Create(ListWorkFilesAsync, "list_work_files",
            "Lists the files in your own workspace with size and when they were last saved."),
        AIFunctionFactory.Create(DeleteWorkFileAsync, "delete_work_file",
            "Deletes a file from your own workspace. Use it when a draft is no longer needed or to make room.")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        var name = arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty("name", out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
        return function switch
        {
            "save_work_file" when name is not null => $"Gem kladden {name} i arbejdsmappen",
            "read_work_file" when name is not null => $"Læs kladden {name} i arbejdsmappen",
            "delete_work_file" when name is not null => $"Slet kladden {name} i arbejdsmappen",
            "list_work_files" => "Vis kladderne i arbejdsmappen",
            _ => null
        };
    }

    private async Task<WorkFileSavedDto> SaveWorkFileAsync(
        AIFunctionArguments arguments,
        [Description("A flat file name, e.g. 'Rapport-del-1.md'. No folders.")] string name,
        [Description("The text to save. Replaces the content if the file already exists.")] string content,
        CancellationToken cancellationToken = default)
    {
        var result = await workspace.SaveAsync(ToolContext.From(arguments).UserId, name, content, cancellationToken);
        return result.IsSuccess
            ? new WorkFileSavedDto
            {
                Name = result.Value!.Name,
                SizeBytes = result.Value.SizeBytes,
                Message = $"Gemt i arbejdsmappen som {result.Value.Name}. Arbejdsmappen er kun til dig: brugeren kan ikke se filen, og den slettes efter nogle dage. " +
                          "Det, brugeren skal have, skal gemmes i dokumenterne med create_file."
            }
            : throw new ToolException(result.Error ?? "Det lykkedes ikke.");
    }

    private async Task<WorkFileTextDto> ReadWorkFileAsync(
        AIFunctionArguments arguments,
        [Description("The file name, as list_work_files shows it.")] string name,
        [Description("Where to start reading (characters). 0 for the start.")] int offset = 0,
        CancellationToken cancellationToken = default)
    {
        var result = await workspace.ReadAsync(ToolContext.From(arguments).UserId, name, offset, ReadChars, cancellationToken);
        if (!result.IsSuccess)
        {
            throw new ToolException(result.Error ?? "Det lykkedes ikke.");
        }

        var segment = result.Value!;
        return new WorkFileTextDto
        {
            Name = segment.Name,
            Text = segment.Text,
            Offset = segment.Offset,
            TotalChars = segment.TotalChars,
            NextOffset = segment.HasMore ? segment.Offset + segment.Text.Length : null
        };
    }

    private async Task<WorkFileListDto> ListWorkFilesAsync(AIFunctionArguments arguments, CancellationToken cancellationToken = default)
    {
        var listing = await workspace.ListAsync(ToolContext.From(arguments).UserId, cancellationToken);
        var zone = time.LocalTimeZone;
        return new WorkFileListDto
        {
            Count = listing.Files.Count,
            MaxFiles = WorkspaceManager.MaxFiles,
            TotalBytes = listing.TotalBytes,
            Files = listing.Files.Select(x => new WorkFileListItemDto
            {
                Name = x.Name,
                SizeBytes = x.SizeBytes,
                UpdatedAt = TimeZoneHelper.ToLocal(x.UpdatedAt, zone).ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture)
            }).ToList(),
            Note = "Arbejdsmappen er kun til dig. Brugeren kan ikke se filerne, og de slettes efter nogle dage."
        };
    }

    private async Task<WorkFileDeletedDto> DeleteWorkFileAsync(
        AIFunctionArguments arguments,
        [Description("The file name, as list_work_files shows it.")] string name,
        CancellationToken cancellationToken = default)
    {
        var result = await workspace.DeleteAsync(ToolContext.From(arguments).UserId, name, cancellationToken);
        return result.IsSuccess
            ? new WorkFileDeletedDto { Name = name.Trim(), Message = "Filen er slettet fra arbejdsmappen." }
            : throw new ToolException(result.Error ?? "Det lykkedes ikke.");
    }
}
