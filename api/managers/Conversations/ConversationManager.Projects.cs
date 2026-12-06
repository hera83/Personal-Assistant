using api.Data.Models;
using api.Managers.Conversations.Dtos;

namespace api.Managers.Conversations;

/// <summary>
/// Samtaler i et projekt (step 18): projektets navn, status, beskrivelse, tags og noter står i konteksten før brugerens besked inden for ca. 10 % af
/// kontekstvinduet, og projektets mappe med undermapper bruges først, når der hentes afsnit fra dokumenterne.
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
    private static readonly HashSet<string> ProjectChangingFunctions = ["link_to_project"];

    private async Task<ProjectContext> ProjectContextAsync(Guid userId, Guid? projectId, int contextLength, CancellationToken cancellationToken)
    {
        if (projectId is not { } id || await projects.GetByIdAsync(userId, id, cancellationToken) is not { } project)
        {
            return NoProject;
        }

        var folderIds = project.FolderId is { } folderId && await documentFolders.GetByIdAsync(userId, folderId, cancellationToken) is not null
            ? await documentFolders.GetSubtreeIdsAsync(userId, folderId, cancellationToken)
            : [];
        var folderPath = project.FolderId is { } folder ? (await documentFolders.GetPathsAsync(userId, [folder], cancellationToken)).GetValueOrDefault(folder) : null;
        var notes = await projects.GetNotesAsync(userId, id, cancellationToken);
        var status = project.Status switch
        {
            ProjectStatus.OnHold => "på pause",
            ProjectStatus.Completed => "afsluttet",
            _ => "aktivt"
        };
        var text = ConversationPromptBuilder.BuildProjectContext(project.Name, status, project.Description, project.Tags, folderIds.Count > 0 ? folderPath : null,
            notes.Select(x => (x.CreatedAt.ToLocalTime().ToString("d. MMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("da-DK")), x.Text)).ToList(),
            ConversationPromptBuilder.MemoryBudgetChars(contextLength));
        return new ProjectContext(id, project.Name, text, folderIds);
    }
}
