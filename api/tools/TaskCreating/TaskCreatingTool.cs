using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using api.Managers.Projects.Dtos;
using api.Managers.Projects.Interfaces;
using api.Tools.TaskCreating.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.TaskCreating;

/// <summary>
/// Opret opgave (step 18): en opgave med ansvarlig og frist i et af brugerens projekter. Uden et projekt i kaldet bruges samtalens eller
/// mødets projekt. Ændrer noget og spørger derfor som standard (Effect = Change, tools.md regel 8).
/// </summary>
public class TaskCreatingTool(IProjectManager projects) : ITool
{
    public const string Title = "Opret opgave";
    public const string ToolName = "tasks_create";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Opretter en opgave med ansvarlig og frist i et af brugerens projekter.";
    public ToolEffect Effect => ToolEffect.Change;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(CreateTaskAsync, "create_task",
            "Creates a task in one of the user's projects, with an optional person responsible and due date. Leave project empty to use the " +
            "project this conversation or meeting belongs to. Give the due date as YYYY-MM-DD; use the date tool to work out dates like \"next friday\".")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        var title = String(arguments, "title")?.Trim() ?? string.Empty;
        var project = String(arguments, "project")?.Trim();
        return $"Opret opgaven »{title}«{(string.IsNullOrEmpty(project) ? string.Empty : $" i {ProjectLinking.ProjectLinkingTool.ProjectText(project)}")}";
    }

    private async Task<CreatedTaskDto> CreateTaskAsync(
        AIFunctionArguments arguments,
        [Description("The task, e.g. \"Lave et udkast til scope for prototypen\".")] string title,
        [Description("The person responsible. Optional.")] string? assignee = null,
        [Description("The due date as YYYY-MM-DD. Optional.")] string? dueDate = null,
        [Description("The project's name exactly as find_projects returns it (its id also works). Empty for this conversation's or meeting's project.")] string? project = null,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var target = string.IsNullOrWhiteSpace(project)
            ? await projects.ProjectOfAsync(context.UserId, context.ConversationId == Guid.Empty ? null : context.ConversationId, context.MeetingId, cancellationToken)
              ?? throw new ToolException("Samtalen hører ikke til et projekt. Spørg brugeren, hvilket projekt opgaven hører til, og find det med find_projects.")
            : await projects.ResolveAsync(context.UserId, project, cancellationToken)
              ?? throw new ToolException("Projektet findes ikke. Find det med find_projects, og brug navnet eller id'et derfra.");

        DateOnly? due = null;
        if (!string.IsNullOrWhiteSpace(dueDate))
        {
            due = DateOnly.TryParseExact(dueDate.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                ? date
                : throw new ToolException("dueDate skal være en dato som ÅÅÅÅ-MM-DD.");
        }

        var result = await projects.AddTaskAsync(context.UserId, target.Id, new ProjectTaskDto { Title = title, Assignee = assignee, DueDate = due }, cancellationToken);
        if (result.Outcome != ProjectOutcome.Success || result.Task is null)
        {
            throw new ToolException(result.Error ?? "Opgaven kunne ikke oprettes.");
        }

        return new CreatedTaskDto
        {
            TaskId = result.Task.Id,
            Title = result.Task.Title,
            Assignee = result.Task.Assignee,
            DueDate = result.Task.DueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Project = target.Name
        };
    }

    private static string? String(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
