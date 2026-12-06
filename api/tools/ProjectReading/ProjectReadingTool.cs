using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using api.Data.Models;
using api.Managers.Projects.Dtos;
using api.Managers.Projects.Interfaces;
using api.Repositories.TaskItems.Dtos;
using api.Tools.ProjectReading.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.ProjectReading;

/// <summary>
/// Vis projekt (step 69): samtalens eller mødets projekt, eller det nævnte, med projektbeskrivelsens sti, noterne, opgaverne (åbne og færdige),
/// filerne i projektets mappe, møderne og leverancerne, så assistenten kan give brugeren en liste over dem eller læse dem op. Kun navne og stier:
/// filernes indhold læses med read_file eller læses op med read_document_aloud. Læser kun brugerens egne data, så det er ikke indhold udefra.
/// </summary>
public class ProjectReadingTool(IProjectManager projects) : ITool
{
    public const string Title = "Vis projekt";
    public const string ToolName = "projects_get";
    public const string FunctionName = "get_project";

    public const int MaxNotes = 30;
    public const int MaxNoteChars = 1000;
    public const int MaxTasks = 50;
    public const int MaxFiles = 50;
    public const int MaxMeetings = 20;
    public const int MaxDeliverables = 20;

    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Viser et projekts noter, opgaver, filer, møder og leverancer, så assistenten kan give dig en liste over dem eller læse dem op.";
    public ToolEffect Effect => ToolEffect.Read;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(GetProjectAsync, FunctionName,
            "Shows a project: the path of the project brief (Projektbeskrivelse.md), the notes, the open and done tasks, the files in the project's " +
            "folder, the meetings and the deliverables (names and paths, not the files' text). Use it when the user asks what a project has, e.g. a " +
            "list of the notes, tasks or files, or what is in the project. Leave project empty for this conversation's project. Read a file with " +
            "read_file, or read it aloud with read_document_aloud.")
    ];

    public string? DescribeCall(string function, JsonElement arguments) =>
        String(arguments, "project")?.Trim() is { Length: > 0 } name ? $"Vis projektet {name}" : "Vis samtalens projekt";

    private async Task<ProjectShownDto> GetProjectAsync(
        AIFunctionArguments arguments,
        [Description("The project's name as the user said it, or its id from find_projects. Empty for the project this conversation or meeting belongs to.")]
        string? project = null,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var target = await projects.TargetAsync(context.UserId, project, context.ConversationId == Guid.Empty ? null : context.ConversationId,
            context.MeetingId, cancellationToken);
        if (target.Project is null)
        {
            throw new ToolException(target.Error ?? "Projektet findes ikke.");
        }

        var content = await projects.GetContentAsync(context.UserId, target.Project.Id, MaxFiles, cancellationToken)
            ?? throw new ToolException("Projektet findes ikke.");
        return Describe(content, target.MatchedFrom);
    }

    /// <summary>Resultatet til modellen ud fra projektets indhold.</summary>
    public static ProjectShownDto Describe(ProjectContentDto content, string? matchedFrom = null)
    {
        var open = content.Tasks.Where(x => !x.IsDone).OrderBy(x => x.DueDate is null).ThenBy(x => x.DueDate).ThenBy(x => x.CreatedAt).ToList();
        var done = content.Tasks.Where(x => x.IsDone).OrderByDescending(x => x.DoneAt ?? x.CreatedAt).ToList();
        var name = content.Project.Name;
        var message = $"Her er projektet {name}. ";
        if (matchedFrom is not null)
        {
            message += $"Brugeren sagde »{matchedFrom}«, så sig navnet på projektet. ";
        }

        message += "Giv brugeren det, der blev spurgt om, kort og som en liste. Filernes indhold er ikke med: læs en fil med read_file, " +
                   "eller læs den op med read_document_aloud.";
        if (content.FileCount > content.Files.Count)
        {
            message += $" Projektet har {content.FileCount} filer, og de {content.Files.Count} nyeste er med.";
        }

        return new ProjectShownDto
        {
            ProjectId = content.Project.Id,
            Project = name,
            Status = content.Project.Status switch
            {
                ProjectStatus.OnHold => "på pause",
                ProjectStatus.Completed => "afsluttet",
                _ => "aktivt"
            },
            Description = string.IsNullOrWhiteSpace(content.Project.Description) ? null : content.Project.Description,
            Tags = content.Project.Tags,
            Folder = content.FolderPath,
            BriefPath = content.Brief?.Path,
            Notes = [.. content.Notes.Take(MaxNotes).Select(x =>
                $"({x.CreatedAt.ToLocalTime().ToString("d. MMM yyyy", Danish)}) {(x.Text.Length > MaxNoteChars ? x.Text[..MaxNoteChars] + " …" : x.Text)}")],
            OpenTasks = [.. open.Take(MaxTasks).Select(x => TaskLine(x, content.MeetingTitles))],
            DoneTasks = [.. done.Take(MaxTasks).Select(x => TaskLine(x, content.MeetingTitles))],
            Files = [.. content.Files.Select(x => x.Path)],
            FileCount = content.FileCount,
            Meetings = [.. content.Meetings.Take(MaxMeetings).Select(x =>
                x.Title + ((x.StartedAt ?? x.CreatedAt).ToLocalTime().ToString(" (d. MMMM yyyy)", Danish)))],
            Deliverables = [.. content.Deliverables.Take(MaxDeliverables).Select(x =>
                (x.Kind == DeliverableKind.PocSpecification ? "POC-specifikation" : "Projektplan") + ": " + x.FileName + x.Status switch
                {
                    DeliverableStatus.Ready => string.Empty,
                    DeliverableStatus.Failed => " (fejlede)",
                    _ => " (laves)"
                })],
            Conversations = content.ConversationCount,
            Message = message
        };
    }

    private static string TaskLine(TaskItemDto task, IReadOnlyDictionary<Guid, string> meetingTitles) =>
        task.Title +
        (task.Assignee is { Length: > 0 } who ? $" (ansvarlig: {who})" : string.Empty) +
        (task.DueDate is { } due ? $" (frist: {due.ToString("dddd d. MMMM yyyy", Danish)})" : string.Empty) +
        (task.MeetingId is { } meeting && meetingTitles.TryGetValue(meeting, out var title) ? $" (fra mødet {title})" : string.Empty);

    private static string? String(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
