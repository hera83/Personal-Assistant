using api.Data.Models;
using api.Managers.Conversations.Dtos;
using api.Managers.Projects;
using api.Tools.ProjectBriefUpdating;
using api.Tools.ProjectCreating;
using api.Tools.ProjectOpening;

namespace api.Managers.Conversations;

/// <summary>
/// Samtaler i et projekt (step 18 og 68): projektets navn, status, beskrivelse, tags, projektbeskrivelsen, de åbne opgaver, noterne og filerne står i
/// konteksten før brugerens besked inden for ca. 20 % af kontekstvinduet, og projektets mappe med undermapper bruges først, når der hentes afsnit
/// fra dokumenterne.
/// </summary>
public partial class ConversationManager
{
    /// <summary>
    /// Har et kald skiftet samtalens projekt (step 67), så siger hændelsen det, og run husker det nye projekt. Ellers null. Ikke i møder.
    /// </summary>
    private async Task<ConversationEventDto?> ProjectChangeAsync(AnswerRun run, ToolCallRecordDto record, CancellationToken cancellationToken)
    {
        if (!record.Ok || run.Call.ConversationId == Guid.Empty || !ProjectChangingFunctions.Contains(record.Name) ||
            await conversations.GetByIdAsync(run.Call.UserId, run.Call.ConversationId, cancellationToken) is not { } conversation ||
            conversation.ProjectId == run.ProjectId)
        {
            return null;
        }

        run.ProjectId = conversation.ProjectId;
        var name = conversation.ProjectId is { } projectId ? (await projects.GetByIdAsync(run.Call.UserId, projectId, cancellationToken))?.Name : null;
        return new ConversationEventDto
        {
            Kind = ConversationEventKind.ProjectChanged,
            ConversationId = conversation.Id,
            AssistantMessageId = run.AnswerId,
            ProjectId = conversation.ProjectId,
            ProjectName = name
        };
    }

    private sealed record ProjectContext(Guid? Id, string? Name, string Text, IReadOnlyCollection<Guid> FolderIds);

    private static readonly ProjectContext NoProject = new(null, null, string.Empty, []);

    /// <summary>Funktioner, der kan skifte samtalens projekt (step 67). Efter et kald tjekkes projektet, og siden får conversation_project.</summary>
    private static readonly HashSet<string> ProjectChangingFunctions =
        ["link_to_project", ProjectOpeningTool.FunctionName, ProjectCreatingTool.FunctionName];

    private async Task<ProjectContext> ProjectContextAsync(Guid userId, Guid? projectId, int contextLength, IReadOnlyList<AvailableTool> available,
        CancellationToken cancellationToken)
    {
        if (projectId is not { } id || await projects.GetByIdAsync(userId, id, cancellationToken) is not { } project)
        {
            return NoProject;
        }

        // Step 68: projektbeskrivelsen (oprettet, hvis den mangler), de åbne opgaver, noterne og filerne, som Åbn projekt også giver.
        var material = await ProjectMaterial.LoadAsync(userId, project, projects, documentFolders, documentFiles, taskItems, cancellationToken);
        var danish = System.Globalization.CultureInfo.GetCultureInfo("da-DK");
        var status = project.Status switch
        {
            ProjectStatus.OnHold => "på pause",
            ProjectStatus.Completed => "afsluttet",
            _ => "aktivt"
        };
        var text = ConversationPromptBuilder.BuildProjectContext(new ConversationPromptBuilder.ProjectContextInput(
                project.Name, status, project.Description, project.Tags, material.FolderIds.Count > 0 ? material.FolderPath : null,
                material.Brief?.Path, material.BriefText,
                [.. material.OpenTasks.Select(x => x.Title + (x.Assignee is { Length: > 0 } who ? $" (ansvarlig: {who})" : string.Empty) +
                    (x.DueDate is { } due ? $" (frist: {due.ToString("d. MMMM yyyy", danish)})" : string.Empty))],
                [.. material.Notes.Select(x => (x.CreatedAt.ToLocalTime().ToString("d. MMM yyyy", danish), x.Text))],
                [.. material.Files.Select(x => x.Path)],
                available.Any(x => x.Function.Name == ProjectBriefUpdatingTool.FunctionName)),
            ConversationPromptBuilder.ProjectBudgetChars(contextLength));
        return new ProjectContext(id, project.Name, text, material.FolderIds);
    }
}
