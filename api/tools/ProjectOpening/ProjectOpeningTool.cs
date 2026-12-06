using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using api.Data.Models;
using api.Managers.Projects;
using api.Managers.Projects.Dtos;
using api.Managers.Projects.Interfaces;
using api.Tools.ProjectOpening.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.ProjectOpening;

/// <summary>
/// Åbn projekt (step 68): knytter samtalen til et af brugerens projekter og giver modellen det, den skal arbejde ud fra: projektbeskrivelsen, de
/// åbne opgaver, de nyeste noter og filerne. Navnet må være skrevet eller hørt lidt forkert (ProjectNames). Ændrer kun samtalens projekt, så det
/// spørger ikke som standard og heller ikke efter indhold udefra.
/// </summary>
public class ProjectOpeningTool(IProjectManager projects) : ITool
{
    public const string Title = "Åbn projekt";
    public const string ToolName = "projects_open";
    public const string FunctionName = "open_project";

    /// <summary>Så meget af projektbeskrivelsen står højst i resultatet. Resten læses med read_file.</summary>
    public const int MaxBriefChars = 6000;

    public const int MaxTasks = 20;
    public const int MaxNotes = 5;
    public const int MaxFiles = 30;

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Åbner et af brugerens projekter i samtalen, så assistenten arbejder ud fra projektbeskrivelsen, opgaverne, noterne og filerne.";
    public ToolEffect Effect => ToolEffect.Change;
    public ToolPermissionMode DefaultMode => ToolPermissionMode.Allow;
    public bool ConfirmAfterExternalContent => false;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(OpenProjectAsync, FunctionName,
            "Opens one of the user's projects in this conversation: the conversation is saved under the project, and you get the project brief " +
            "(Projektbeskrivelse.md), the open tasks, the newest notes and the files. Call it right away when the user wants to work on, open, " +
            "continue or talk about a project. Give the name as the user said it; a name that is written or heard slightly wrong is found. " +
            "If more projects match, the result has a question for the user. If none matches, ask whether to create it with create_project.")
    ];

    public string? DescribeCall(string function, JsonElement arguments) => $"Åbn projektet {String(arguments, "project")?.Trim() ?? "?"}";

    private async Task<ProjectOpenedDto> OpenProjectAsync(
        AIFunctionArguments arguments,
        [Description("The project's name as the user said it, or its id from find_projects.")] string project,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        if (context.ConversationId == Guid.Empty)
        {
            throw new ToolException("Et projekt kan kun åbnes i en samtale. I et møde knyttes mødet til projektet med link_to_project.");
        }

        var target = await FindAsync(context.UserId, project, cancellationToken);
        if (target.Project is null)
        {
            return target.Opened;
        }

        var result = await projects.OpenAsync(context.UserId, target.Project.Id, context.ConversationId, cancellationToken);
        if (result.Outcome != ProjectOutcome.Success || result.Material is null)
        {
            throw new ToolException("Samtalen findes ikke, så projektet kan ikke åbnes i den.");
        }

        return Describe(result.Material, opened: true, target.MatchedFrom);
    }

    /// <summary>Projektet ud fra id eller navn, eller et resultat med spørgsmålet (flere ligner). Intet, der ligner, giver en fejl til modellen.</summary>
    private async Task<(Repositories.Projects.Dtos.ProjectDto? Project, string? MatchedFrom, ProjectOpenedDto Opened)> FindAsync(Guid userId, string? project,
        CancellationToken cancellationToken)
    {
        var text = project?.Trim() ?? string.Empty;
        if (text.Length == 0)
        {
            throw new ToolException("Skriv projektets navn, som brugeren sagde det.");
        }

        if (Guid.TryParse(text, out _) && await projects.ResolveAsync(userId, text, cancellationToken) is { } byId)
        {
            return (byId, null, new ProjectOpenedDto());
        }

        var found = await projects.ResolveNameAsync(userId, text, cancellationToken);
        if (found.Project is { } match)
        {
            return (match.Project, match.Kind == ProjectMatchKind.Sure ? text : null, new ProjectOpenedDto());
        }

        if (found.Suggestions.Count > 0)
        {
            var question = ProjectNames.Question(found.Suggestions);
            return (null, null, new ProjectOpenedDto
            {
                Opened = false,
                Question = question,
                Suggestions = [.. found.Suggestions.Select(x => x.Project.Name)],
                Message = $"Projektet er ikke åbnet, fordi flere projekter ligner »{text}«. Spørg brugeren: »{question}« Kald så open_project igen med navnet."
            });
        }

        var all = await projects.FindAsync(userId, null, 20, cancellationToken);
        throw new ToolException(all.Count == 0
            ? $"Brugeren har ingen projekter, og intet hedder »{text}«. Spørg, om projektet skal oprettes med create_project."
            : $"Intet projekt hedder eller ligner »{text}«. Brugerens projekter er: {string.Join(", ", all.Select(x => x.Project.Name))}. " +
              "Spørg, om det er et af dem, eller om projektet skal oprettes med create_project.");
    }

    /// <summary>Resultatet til modellen ud fra projektets materiale. Bruges også af Opret projekt.</summary>
    public static ProjectOpenedDto Describe(ProjectMaterialDto material, bool opened, string? matchedFrom = null, bool created = false)
    {
        var danish = CultureInfo.GetCultureInfo("da-DK");
        var brief = material.BriefText ?? string.Empty;
        var truncated = brief.Length > MaxBriefChars;
        var name = material.Project.Name;
        var message = created
            ? $"Projektet {name} er oprettet med en projektbeskrivelse og åbnet, og samtalen gemmes under det."
            : $"Projektet {name} er åbnet, og samtalen gemmes under det.";
        if (matchedFrom is not null)
        {
            message += $" Brugeren sagde »{matchedFrom}«, så sig navnet på projektet, så brugeren kan høre, at det er det rigtige.";
        }

        message += " Fortæl kort, hvor projektet står ud fra projektbeskrivelsen, og spørg, hvad brugeren vil arbejde videre med. " +
                   "Det, I bliver enige om, skriver du i projektbeskrivelsen med update_project_brief.";
        if (truncated)
        {
            message += $" Projektbeskrivelsen er afkortet: læs resten med read_file og stien {material.Brief?.Path}.";
        }

        return new ProjectOpenedDto
        {
            Opened = opened,
            ProjectId = material.Project.Id,
            Project = name,
            Status = material.Project.Status switch
            {
                ProjectStatus.OnHold => "på pause",
                ProjectStatus.Completed => "afsluttet",
                _ => "aktivt"
            },
            Description = material.Project.Description,
            Folder = material.FolderPath,
            BriefPath = material.Brief?.Path,
            Brief = truncated ? brief[..MaxBriefChars] + "\n…" : brief,
            OpenTasks = [.. material.OpenTasks.Take(MaxTasks).Select(x =>
                x.Title + (x.Assignee is { Length: > 0 } who ? $" (ansvarlig: {who})" : string.Empty) +
                (x.DueDate is { } due ? $" (frist: {due.ToString("dddd d. MMMM yyyy", danish)})" : string.Empty))],
            Notes = [.. material.Notes.Take(MaxNotes).Select(x => $"({x.CreatedAt.ToLocalTime().ToString("d. MMM yyyy", danish)}) {x.Text}")],
            Files = [.. material.Files.Take(MaxFiles).Select(x => x.Path)],
            Message = message
        };
    }

    private static string? String(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
