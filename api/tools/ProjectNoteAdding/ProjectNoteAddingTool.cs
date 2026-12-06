using System.ComponentModel;
using System.Text.Json;
using api.Data.Models;
using api.Managers.Projects.Dtos;
using api.Managers.Projects.Interfaces;
using api.Tools.ProjectNoteAdding.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.ProjectNoteAdding;

/// <summary>
/// Tilføj note (step 69): en note i samtalens eller mødets projekt, eller det nævnte, som på projektsiden. Ændrer kun brugerens eget projekt, og
/// noten kan slettes på projektsiden, så det spørger ikke som standard (tools.md regel 8), men efter indhold udefra spørger det (regel 11).
/// </summary>
public class ProjectNoteAddingTool(IProjectManager projects) : ITool
{
    public const string Title = "Tilføj note";
    public const string ToolName = "projects_add_note";
    public const string FunctionName = "add_project_note";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Tilføjer en note i et projekt, som du kan se på projektsiden under Noter.";
    public ToolEffect Effect => ToolEffect.Change;
    public ToolPermissionMode DefaultMode => ToolPermissionMode.Allow;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(AddProjectNoteAsync, FunctionName,
            "Adds a note to a project, shown on the project's page under Noter. Use it when the user asks you to note, write down or make a note of " +
            "something in a project. Leave project empty for this conversation's project. What you and the user agree on about the project itself " +
            "(goals, requirements, decisions, open questions, next steps) goes in the project brief with update_project_brief instead.")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        var text = Short(String(arguments, "text"));
        return String(arguments, "project")?.Trim() is { Length: > 0 } name
            ? $"Tilføj noten »{text}« i projektet {name}"
            : $"Tilføj noten »{text}« i samtalens projekt";
    }

    private async Task<ProjectNoteAddedDto> AddProjectNoteAsync(
        AIFunctionArguments arguments,
        [Description("The note in Danish, written to the user.")] string text,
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

        var result = await projects.AddNoteAsync(context.UserId, target.Project.Id, text ?? string.Empty, cancellationToken);
        if (result.Outcome != ProjectOutcome.Success || result.Note is null)
        {
            throw new ToolException(result.Error ?? "Projektet findes ikke.");
        }

        return new ProjectNoteAddedDto
        {
            Project = target.Project.Name,
            NoteId = result.Note.Id,
            Text = result.Note.Text,
            Message = $"Noten er tilføjet i projektet {target.Project.Name}, og brugeren kan se den på projektsiden under Noter." +
                      (target.MatchedFrom is null ? string.Empty : $" Brugeren sagde »{target.MatchedFrom}«, så sig navnet på projektet.")
        };
    }

    private static string Short(string? text)
    {
        var line = string.Join(' ', (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return line.Length <= 200 ? line : line[..200] + "…";
    }

    private static string? String(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
