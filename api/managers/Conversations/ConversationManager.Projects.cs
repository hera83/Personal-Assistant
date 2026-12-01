using api.Data.Models;

namespace api.Managers.Conversations;

/// <summary>
/// Samtaler i et projekt (step 18): projektets navn, status, beskrivelse, tags og noter står i konteksten før brugerens besked inden for ca. 10 % af
/// kontekstvinduet, og projektets mappe med undermapper bruges først, når der hentes afsnit fra dokumenterne.
/// </summary>
public partial class ConversationManager
{
    private sealed record ProjectContext(string Text, IReadOnlyCollection<Guid> FolderIds);

    private static readonly ProjectContext NoProject = new(string.Empty, []);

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
        return new ProjectContext(text, folderIds);
    }
}
