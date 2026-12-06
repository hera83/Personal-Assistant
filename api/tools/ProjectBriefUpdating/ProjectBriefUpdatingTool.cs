using System.ComponentModel;
using System.Text.Json;
using api.Data.Models;
using api.Managers.Projects;
using api.Managers.Projects.Dtos;
using api.Managers.Projects.Interfaces;
using api.Tools.ProjectBriefUpdating.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.ProjectBriefUpdating;

/// <summary>
/// Opdatér projektbeskrivelsen (step 68): tilføjer punkter til et afsnit i projektbeskrivelsen eller skriver afsnittet om, i samtalens projekt eller
/// det nævnte. Den gamle tekst bliver en version, og resten af dokumentet bliver, som det er (ProjectBrief). Ændrer kun brugerens eget projekt, så
/// det spørger ikke som standard, men efter indhold udefra spørger det (tools.md regel 11), så en webside eller en mail ikke kan skrive i den.
/// </summary>
public class ProjectBriefUpdatingTool(IProjectManager projects) : ITool
{
    public const string Title = "Opdatér projektbeskrivelsen";
    public const string ToolName = "projects_brief";
    public const string FunctionName = "update_project_brief";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Skriver det, brugeren og assistenten bliver enige om, i projektets projektbeskrivelse.";
    public ToolEffect Effect => ToolEffect.Change;
    public ToolPermissionMode DefaultMode => ToolPermissionMode.Allow;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(UpdateProjectBriefAsync, FunctionName,
            "Writes in the project brief (Projektbeskrivelse.md) of the conversation's project, or the named project. Use it, without asking first, " +
            "whenever you and the user agree on something in a project: a goal, a requirement or idea, a decision, an open question or a next step. " +
            "mode \"add\" adds the text as bullet points to the section (points already there are skipped); mode \"replace\" rewrites the whole " +
            "section with the text. Sections: Formål, Baggrund, Mål, Krav og idéer, Beslutninger, Åbne spørgsmål, Næste skridt. The old text is kept as a version.")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        var section = ProjectBrief.SectionName(String(arguments, "section")) ?? String(arguments, "section") ?? "?";
        var text = Short(String(arguments, "text"));
        return string.Equals(String(arguments, "mode")?.Trim(), "replace", StringComparison.OrdinalIgnoreCase)
            ? $"Skriv afsnittet »{section}« i projektbeskrivelsen om: {text}"
            : $"Tilføj til afsnittet »{section}« i projektbeskrivelsen: {text}";
    }

    private async Task<ProjectBriefUpdatedDto> UpdateProjectBriefAsync(
        AIFunctionArguments arguments,
        [Description("The section: Formål, Baggrund, Mål, Krav og idéer, Beslutninger, Åbne spørgsmål or Næste skridt.")] string section,
        [Description("The text in Danish, written to the user. For \"add\": one point per line. For \"replace\": the whole new section.")] string text,
        [Description("\"add\" (default) adds points to the section, \"replace\" rewrites the section.")] string? mode = null,
        [Description("The project's name, or empty for the conversation's project.")] string? project = null,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var replace = (mode?.Trim().ToLowerInvariant()) switch
        {
            null or "" or "add" or "append" or "tilføj" => false,
            "replace" or "rewrite" or "erstat" => true,
            _ => throw new ToolException("mode skal være \"add\" eller \"replace\".")
        };

        var target = string.IsNullOrWhiteSpace(project)
            ? await projects.ProjectOfAsync(context.UserId, context.ConversationId == Guid.Empty ? null : context.ConversationId, context.MeetingId,
                cancellationToken)
            : await projects.ResolveAsync(context.UserId, project, cancellationToken);
        if (target is null)
        {
            throw new ToolException(string.IsNullOrWhiteSpace(project)
                ? "Samtalen hører ikke til et projekt. Åbn projektet med open_project først, eller giv projektets navn."
                : "Projektet findes ikke. Find det med find_projects, eller åbn det med open_project.");
        }

        var result = await projects.UpdateBriefAsync(context.UserId, target.Id, section ?? string.Empty, text ?? string.Empty, replace, cancellationToken);
        if (result.Outcome != ProjectOutcome.Success)
        {
            throw new ToolException(result.Error ?? "Projektet findes ikke.");
        }

        return new ProjectBriefUpdatedDto
        {
            Project = target.Name,
            Path = result.Path,
            Section = result.Section,
            Added = result.Added,
            Replaced = result.Replaced,
            SectionText = result.SectionText,
            Message = !result.Changed
                ? $"Afsnittet »{result.Section}« havde det allerede, så projektbeskrivelsen er ikke ændret."
                : result.Replaced
                    ? $"Afsnittet »{result.Section}« i projektbeskrivelsen ({result.Path}) er skrevet om. Den gamle tekst er gemt som en version."
                    : $"{result.Added} {(result.Added == 1 ? "punkt" : "punkter")} er tilføjet til afsnittet »{result.Section}« i projektbeskrivelsen ({result.Path})."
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
