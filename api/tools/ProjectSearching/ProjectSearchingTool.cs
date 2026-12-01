using System.ComponentModel;
using System.Text.Json;
using api.Data.Models;
using api.Managers.Projects.Interfaces;
using api.Tools.ProjectSearching.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.ProjectSearching;

/// <summary>
/// Find projekt (step 18): brugerens projekter med navn, beskrivelse, status, tags, mappen og antallet af samtaler, møder og åbne opgaver.
/// Læser kun brugerens egne data, så det er ikke indhold udefra.
/// </summary>
public class ProjectSearchingTool(IProjectManager projects) : ITool
{
    public const string Title = "Find projekt";
    public const string ToolName = "projects_find";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Finder brugerens projekter ud fra navn, beskrivelse eller tags.";
    public ToolEffect Effect => ToolEffect.Read;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(FindProjectsAsync, "find_projects",
            "Finds the user's projects by words in the name, description or tags, or lists all projects when the query is empty. Returns the id, " +
            "name, description, status, tags, the folder with the project's files and the number of conversations, meetings and open tasks, and " +
            "the project this conversation or meeting belongs to.")
    ];

    public string? DescribeCall(string function, JsonElement arguments) => null;

    private async Task<ProjectSearchResultDto> FindProjectsAsync(
        AIFunctionArguments arguments,
        [Description("Words to look for, e.g. \"kundeportal\". Empty to list all projects.")] string? query = null,
        [Description("How many projects to return, 1-20. Default 10.")] int maxResults = 10,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var found = await projects.FindAsync(context.UserId, query, maxResults, cancellationToken);
        var current = await projects.ProjectOfAsync(context.UserId, context.ConversationId == Guid.Empty ? null : context.ConversationId, context.MeetingId,
            cancellationToken);
        return new ProjectSearchResultDto
        {
            Projects = [.. found.Select(x => new ProjectHitDto
            {
                ProjectId = x.Project.Id,
                Name = x.Project.Name,
                Description = x.Project.Description,
                Status = x.Project.Status switch { ProjectStatus.OnHold => "on_hold", ProjectStatus.Completed => "completed", _ => "active" },
                Tags = x.Project.Tags,
                Folder = x.FolderPath,
                Conversations = x.ConversationCount,
                Meetings = x.MeetingCount,
                OpenTasks = x.OpenTaskCount
            })],
            CurrentProject = current?.Name
        };
    }
}
