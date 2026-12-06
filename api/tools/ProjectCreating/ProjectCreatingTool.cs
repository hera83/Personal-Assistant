using System.ComponentModel;
using System.Text.Json;
using api.Managers.Projects.Dtos;
using api.Managers.Projects.Interfaces;
using api.Tools.ProjectOpening;
using api.Tools.ProjectOpening.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.ProjectCreating;

/// <summary>
/// Opret projekt (step 68): opretter et projekt med mappen og projektbeskrivelsen og åbner det i samtalen. Laver en ny mappe og et nyt projekt, så
/// det spørger som standard (Effect = Change, tools.md regel 8): et forkert hørt navn skal ikke blive til et projekt.
/// </summary>
public class ProjectCreatingTool(IProjectManager projects) : ITool
{
    public const string Title = "Opret projekt";
    public const string ToolName = "projects_create";
    public const string FunctionName = "create_project";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Opretter et nyt projekt med en mappe og en projektbeskrivelse og åbner det i samtalen.";
    public ToolEffect Effect => ToolEffect.Change;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(CreateProjectAsync, FunctionName,
            "Creates a new project for the user with a folder under Projekter and a project brief (Projektbeskrivelse.md), and opens it in this " +
            "conversation, so the conversation is saved under it. Use it when the user asks for a new project, or agrees to create one that " +
            "open_project could not find. The user approves it on a card.")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        var name = String(arguments, "name")?.Trim();
        return $"Opret projektet »{(string.IsNullOrEmpty(name) ? "?" : name)}«, og åbn det i samtalen";
    }

    private async Task<ProjectOpenedDto> CreateProjectAsync(
        AIFunctionArguments arguments,
        [Description("The project's name, at most 100 characters, e.g. \"Vagtplanlægning\".")] string name,
        [Description("One or two sentences about what the project is for, written to the user. Empty if the user has not said.")] string? description = null,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var result = await projects.CreateAndOpenAsync(context.UserId, context.ConversationId == Guid.Empty ? null : context.ConversationId,
            name ?? string.Empty, description, cancellationToken);
        if (result.Outcome == ProjectOutcome.NameTaken)
        {
            throw new ToolException("Brugeren har allerede et projekt med det navn. Åbn det med open_project i stedet.");
        }

        if (result.Outcome != ProjectOutcome.Success || result.Material is null)
        {
            throw new ToolException(result.Error ?? "Projektet kunne ikke oprettes.");
        }

        return ProjectOpeningTool.Describe(result.Material, opened: context.ConversationId != Guid.Empty, created: true);
    }

    private static string? String(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
