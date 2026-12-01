using System.ComponentModel;
using System.Text.Json;
using api.Managers.Projects.Dtos;
using api.Managers.Projects.Interfaces;
using api.Tools.ProjectLinking.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.ProjectLinking;

/// <summary>
/// Knyt til projekt (step 18): knytter samtalen, mødet, assistenten svarer i, eller et andet møde til et af brugerens projekter. Ændrer
/// noget og spørger derfor som standard (Effect = Change, tools.md regel 8).
/// </summary>
public class ProjectLinkingTool(IProjectManager projects) : ITool
{
    public const string Title = "Knyt til projekt";
    public const string ToolName = "projects_link";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Knytter samtalen eller et møde til et af brugerens projekter.";
    public ToolEffect Effect => ToolEffect.Change;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(LinkToProjectAsync, "link_to_project",
            "Links this conversation, or a meeting, to one of the user's projects so it shows on the project page and its answers use the " +
            "project's files and notes. Give the project's name exactly as find_projects returns it. Leave meetingId empty to link this conversation " +
            "(or the meeting you are answering in).")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        var what = string.IsNullOrWhiteSpace(String(arguments, "meetingId")) ? "samtalen" : "mødet";
        return $"Knyt {what} til {ProjectText(String(arguments, "project"))}";
    }

    /// <summary>"projektet Kundeportal", eller "projektet med id …", når modellen har givet id'et (bekræftelseskortet er synkront).</summary>
    public static string ProjectText(string? project)
    {
        var text = project?.Trim();
        return string.IsNullOrEmpty(text) ? "projektet ?" : Guid.TryParse(text, out var id) ? $"projektet med id {id}" : $"projektet {text}";
    }

    private async Task<ProjectLinkResultDto> LinkToProjectAsync(
        AIFunctionArguments arguments,
        [Description("The project's name exactly as find_projects returns it (its id also works).")] string project,
        [Description("The meeting id from find_meetings. Empty for this conversation or the meeting you are answering in.")] string? meetingId = null,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var target = await projects.ResolveAsync(context.UserId, project ?? string.Empty, cancellationToken)
                     ?? throw new ToolException("Projektet findes ikke. Find det med find_projects, og brug navnet eller id'et derfra.");

        Guid? meeting = context.MeetingId;
        if (!string.IsNullOrWhiteSpace(meetingId))
        {
            meeting = Guid.TryParse(meetingId.Trim(), out var id) ? id : throw new ToolException("meetingId er ikke et gyldigt id. Brug id'et fra find_meetings.");
        }

        var outcome = await projects.LinkAsync(context.UserId, target.Id, meeting is null ? context.ConversationId : null, meeting, cancellationToken);
        if (outcome != ProjectOutcome.Success)
        {
            throw new ToolException(meeting is null
                ? "Samtalen kan ikke knyttes til et projekt. En samtale, der ikke gemmes i historikken, kan ikke knyttes til et projekt."
                : "Mødet findes ikke.");
        }

        var what = meeting is null ? "conversation" : "meeting";
        return new ProjectLinkResultDto
        {
            ProjectId = target.Id,
            Project = target.Name,
            Linked = what,
            Message = $"{(meeting is null ? "Samtalen" : "Mødet")} hører nu til projektet {target.Name}."
        };
    }

    private static string? String(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
