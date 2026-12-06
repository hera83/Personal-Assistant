using System.Text;
using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Managers.Projects.Dtos;
using api.Repositories.Conversations.Dtos;
using api.Repositories.ModelRoles.Dtos;

namespace api.Managers.Projects;

/// <summary>
/// Projektbeskrivelsen bygges op efter samtalen (step 70, ProjectBriefWorker): når en samtale i et projekt har stået stille i
/// Projects:BriefIdleMinutes, læser rollen Hukommelse projektbeskrivelsen og de nye beskeder og svarer med punkter i skabelonens afsnit
/// (ProjectBriefPrompts). Punkterne lægges i afsnittene uden dubletter (ProjectBrief.Add), og filen gemmes som en ny version med kilden
/// Assistant. Intet nyt giver ingen ny version. Kun samtaler, der gemmes, og kun brugerens beskeder og assistentens svar (værktøjernes
/// resultater står ikke i beskederne). Rollens kontekstvindue og Hold indlæst sendes med (aiservers.md regel 15).
/// </summary>
public partial class ProjectManager
{
    public async Task<bool> ProcessNextBriefAsync(CancellationToken cancellationToken = default)
    {
        var selection = await modelRoles.GetSelectionAsync(AiModelRoles.Memory, cancellationToken);
        if (selection is null || !selection.ServerIsActive)
        {
            return false;
        }

        var idle = TimeSpan.FromMinutes(Math.Max(0, configuration.GetValue("Projects:BriefIdleMinutes", 10)));
        var pending = (await conversations.GetPendingBriefsAsync(Now - idle, 1, cancellationToken)).FirstOrDefault();
        if (pending is null)
        {
            return false;
        }

        var messages = await conversations.GetMessagesAsync(pending.UserId, pending.ConversationId, cancellationToken);

        // Til og med den nyeste besked, jobbet har set. Kommer der nye beskeder bagefter, behandles samtalen igen, når den har stået stille.
        var processedAt = messages.Count == 0 ? pending.LastMessageAt : new[] { pending.LastMessageAt, messages.Max(x => x.CreatedAt) }.Max();
        var fresh = messages
            .Where(x => x.Role is ConversationRoles.User or ConversationRoles.Assistant && x.Status != ConversationMessageStatus.Streaming &&
                        !string.IsNullOrWhiteSpace(x.Content) && (pending.BriefProcessedAt is null || x.CreatedAt > pending.BriefProcessedAt))
            .ToList();
        var added = fresh.Any(x => x.Role == ConversationRoles.User) ? await AddFromConversationAsync(pending, fresh, selection, cancellationToken) : 0;

        await conversations.SetBriefProcessedAsync(pending.UserId, pending.ConversationId, pending.ProjectId, processedAt, cancellationToken);
        logger.LogInformation("Processed conversation {ConversationId} for the brief of project {ProjectId}: {Added} new items",
            pending.ConversationId, pending.ProjectId, added);
        return true;
    }

    // Punkterne fra de nye beskeder lagt i projektbeskrivelsen. Antallet af nye punkter.
    private async Task<int> AddFromConversationAsync(PendingProjectBriefDto pending, List<ConversationMessageDto> fresh, ModelRoleSelectionDto selection,
        CancellationToken cancellationToken)
    {
        var project = await projects.GetByIdAsync(pending.UserId, pending.ProjectId, cancellationToken);
        if (project is null)
        {
            return 0;
        }

        var brief = await ProjectBriefFiles.EnsureAsync(pending.UserId, project, projects, folders, files, cancellationToken);
        var current = brief is null ? null : await ProjectBriefFiles.ReadAsync(pending.UserId, brief.FileId, files, cancellationToken);
        if (brief is null || current is null)
        {
            return 0;
        }

        var adapter = adapters.Get(selection.ServerType);
        var model = await aiServerModels.GetByIdAsync(selection.AiServerModelId, cancellationToken);
        var thinking = model?.Capabilities.Contains(AiModelCapabilities.Thinking) == true;
        var answer = await AskAsync(adapter, selection, thinking,
            ProjectBriefPrompts.BuildMessages(project.Name, current, fresh, selection.ContextLength), cancellationToken);
        var items = ProjectBriefPrompts.Parse(answer);
        if (items.Count == 0)
        {
            return 0;
        }

        // Brugeren kan have rettet filen, mens modellen svarede: punkterne lægges i den nyeste tekst.
        var markdown = await ProjectBriefFiles.ReadAsync(pending.UserId, brief.FileId, files, cancellationToken);
        if (markdown is null)
        {
            return 0;
        }

        var original = markdown;
        var added = 0;
        foreach (var section in items.GroupBy(x => x.Section))
        {
            (markdown, var count) = ProjectBrief.Add(markdown, section.Key, section.Select(x => x.Text));
            added += count;
        }

        return markdown != original && await ProjectBriefFiles.SaveAsync(pending.UserId, brief.FileId, markdown, files, cancellationToken) ? added : 0;
    }

    /// <summary>Ét kald til rollens model uden værktøjer og uden tænkning med JSON-skemaet. Svaret samles fra strømmen.</summary>
    private static async Task<string> AskAsync(IAiServerAdapter adapter, ModelRoleSelectionDto selection, bool thinking, List<AiChatMessageDto> messages,
        CancellationToken cancellationToken)
    {
        var capabilities = adapter.CapabilitiesFor(selection.ServerCapabilities);
        var request = new AiChatRequestDto
        {
            Model = selection.ModelName,
            Messages = messages,
            Temperature = 0.2,
            MaxTokens = ProjectBriefPrompts.MaxTokens,
            ContextLength = capabilities.HasFlag(AiServerCapabilities.ContextInfo) ? selection.ContextLength : null,
            KeepAlive = capabilities.HasFlag(AiServerCapabilities.KeepLoaded) ? selection.KeepAlive : null,
            Think = thinking ? false : null,
            ResponseSchema = ProjectBriefPrompts.Schema
        };

        var text = new StringBuilder();
        await foreach (var chunk in adapter.ChatStreamAsync(new AiServerConnection(selection.BaseUrl, selection.ApiKey, selection.RequestTimeoutSeconds),
                           request, cancellationToken))
        {
            text.Append(chunk.Content);
        }

        return text.ToString();
    }
}
