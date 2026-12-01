using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.Realtime;
using api.Managers.Embeddings;
using api.Managers.Memories.Dtos;
using api.Managers.Memories.Interfaces;
using api.Repositories.AiServerModels.Interfaces;
using api.Repositories.Conversations.Interfaces;
using api.Repositories.MemoryItems.Dtos;
using api.Repositories.MemoryItems.Interfaces;
using api.Repositories.Notifications.Interfaces;
using api.Repositories.ModelRoles.Interfaces;
using api.Repositories.UserSettings.Interfaces;
using api.Repositories.Meetings.Interfaces;
using api.Repositories.TranscriptSegments.Interfaces;

namespace api.Managers.Memories;

/// <summary>
/// Hukommelsen (step 13). Siden Hukommelse og værktøjerne ligger her, og baggrundsjobbets resuméer og forslag i MemoryManager.Processing.cs.
/// Med Læring og hukommelse slået fra gemmes og bruges intet nyt, men brugeren kan stadig se, rette og slette det, der findes.
/// </summary>
public partial class MemoryManager(
    IMemoryItemRepository memoryItems,
    IConversationRepository conversations,
    IMeetingRepository meetings,
    ITranscriptSegmentRepository transcriptSegments,
    IUserSettingRepository userSettings,
    IModelRoleRepository modelRoles,
    IAiServerModelRepository aiServerModels,
    INotificationRepository notifications,
    AiAdapterFactory adapters,
    VoiceActivity voiceActivity,
    IConfiguration configuration,
    TimeProvider time,
    ILogger<MemoryManager> logger) : IMemoryManager
{
    /// <summary>Så mange træffere giver søgeværktøjerne højst.</summary>
    public const int MaxSearchResults = 10;

    public async Task<MemoryOverviewDto> GetOverviewAsync(Guid userId, CancellationToken cancellationToken = default) => new()
    {
        LearningAndMemory = (await userSettings.GetAsync(userId, cancellationToken)).LearningAndMemory,
        Items = await memoryItems.GetAllAsync(userId, cancellationToken)
    };

    public async Task<SaveMemoryResultDto> CreateAsync(Guid userId, SaveMemoryDto dto, CancellationToken cancellationToken = default)
    {
        var text = MemoryPrompts.Clean(dto.Text);
        var invalid = Validate(text);
        if (invalid is not null)
        {
            return new SaveMemoryResultDto { Outcome = invalid.Value };
        }

        var existing = await FindSameAsync(userId, text, null, cancellationToken);
        if (existing?.Status == MemoryStatus.Suggested)
        {
            await memoryItems.UpdateAsync(userId, existing.Id, new UpdateMemoryItemDto { Category = dto.Category, Text = text }, cancellationToken);
            return new SaveMemoryResultDto { Outcome = SaveMemoryOutcome.Success, Item = await memoryItems.ApproveAsync(userId, existing.Id, cancellationToken) };
        }

        if (existing is not null)
        {
            return new SaveMemoryResultDto { Outcome = SaveMemoryOutcome.Duplicate, Item = existing };
        }

        var created = await memoryItems.CreateAsync(userId, new CreateMemoryItemDto
        {
            Category = dto.Category,
            Text = text,
            Status = MemoryStatus.Approved,
            Source = MemorySource.User
        }, cancellationToken);
        return new SaveMemoryResultDto { Outcome = SaveMemoryOutcome.Success, Item = created };
    }

    public async Task<SaveMemoryResultDto> UpdateAsync(Guid userId, Guid id, SaveMemoryDto dto, CancellationToken cancellationToken = default)
    {
        var text = MemoryPrompts.Clean(dto.Text);
        var invalid = Validate(text);
        if (invalid is not null)
        {
            return new SaveMemoryResultDto { Outcome = invalid.Value };
        }

        var existing = await FindSameAsync(userId, text, id, cancellationToken);
        if (existing is not null)
        {
            return new SaveMemoryResultDto { Outcome = SaveMemoryOutcome.Duplicate, Item = existing };
        }

        var updated = await memoryItems.UpdateAsync(userId, id, new UpdateMemoryItemDto { Category = dto.Category, Text = text }, cancellationToken);
        return new SaveMemoryResultDto { Outcome = updated is null ? SaveMemoryOutcome.NotFound : SaveMemoryOutcome.Success, Item = updated };
    }

    public Task<MemoryItemDto?> ApproveAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        memoryItems.ApproveAsync(userId, id, cancellationToken);

    public Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        memoryItems.DeleteAsync(userId, id, cancellationToken);

    public Task<int> DeleteAllAsync(Guid userId, CancellationToken cancellationToken = default) =>
        memoryItems.DeleteAllForUserAsync(userId, cancellationToken);

    public async Task<RememberResultDto> RememberAsync(Guid userId, Guid? conversationId, bool hasExternalContent, MemoryCategory category, string text,
        CancellationToken cancellationToken = default)
    {
        if (!(await userSettings.GetAsync(userId, cancellationToken)).LearningAndMemory)
        {
            return new RememberResultDto { Outcome = RememberOutcome.Disabled };
        }

        text = MemoryPrompts.Clean(text);
        var invalid = Validate(text);
        if (invalid is not null)
        {
            return new RememberResultDto { Outcome = invalid == SaveMemoryOutcome.Empty ? RememberOutcome.Empty : RememberOutcome.TooLong };
        }

        var existing = await FindSameAsync(userId, text, null, cancellationToken);
        if (existing?.Status == MemoryStatus.Approved)
        {
            return new RememberResultDto { Outcome = RememberOutcome.AlreadyKnown, Item = existing };
        }

        if (existing is not null)
        {
            // Et forslag, som brugeren nu selv beder om at huske. Efter indhold udefra kan det stadig være plantet, så det venter.
            return hasExternalContent
                ? new RememberResultDto { Outcome = RememberOutcome.AlreadySuggested, Item = existing }
                : new RememberResultDto { Outcome = RememberOutcome.Saved, Item = await memoryItems.ApproveAsync(userId, existing.Id, cancellationToken) };
        }

        var created = await memoryItems.CreateAsync(userId, new CreateMemoryItemDto
        {
            Category = category,
            Text = text,
            Status = hasExternalContent ? MemoryStatus.Suggested : MemoryStatus.Approved,
            Source = conversationId is null ? MemorySource.Meeting : MemorySource.Conversation,
            SourceConversationId = conversationId
        }, cancellationToken);
        return new RememberResultDto { Outcome = hasExternalContent ? RememberOutcome.Suggested : RememberOutcome.Saved, Item = created };
    }

    public async Task<MemorySearchResultDto> SearchAsync(Guid userId, string query, int take, CancellationToken cancellationToken = default)
    {
        if (!(await userSettings.GetAsync(userId, cancellationToken)).LearningAndMemory)
        {
            return new MemorySearchResultDto { Disabled = true };
        }

        take = Math.Clamp(take, 1, MaxSearchResults);
        var vector = await EmbeddingQuery.CreateAsync(query, modelRoles, adapters, voiceActivity, configuration, logger, cancellationToken);
        var found = await memoryItems.SearchAsync(userId, query, take, approvedOnly: true, vector, cancellationToken);
        return found.Count > 0
            ? new MemorySearchResultDto { Items = found }
            : new MemorySearchResultDto { Newest = true, Items = await memoryItems.GetApprovedAsync(userId, take, cancellationToken) };
    }

    public async Task<ConversationSearchResultDto> SearchConversationsAsync(Guid userId, Guid currentConversationId, string query, int take,
        CancellationToken cancellationToken = default)
    {
        var settings = await userSettings.GetAsync(userId, cancellationToken);
        if (!settings.SaveConversationHistory || !settings.LearningAndMemory)
        {
            return new ConversationSearchResultDto { Disabled = true };
        }

        var vector = await EmbeddingQuery.CreateAsync(query, modelRoles, adapters, voiceActivity, configuration, logger, cancellationToken);
        return new ConversationSearchResultDto
        {
            Hits = await conversations.SearchAsync(userId, query, Math.Clamp(take, 1, MaxSearchResults), currentConversationId, vector, cancellationToken)
        };
    }

    private static SaveMemoryOutcome? Validate(string text) =>
        text.Length == 0 ? SaveMemoryOutcome.Empty
        : text.Length > MemoryPrompts.MaxTextLength ? SaveMemoryOutcome.TooLong
        : null;

    /// <summary>En anden hukommelse eller et forslag med samme tekst (uden forskel på store og små bogstaver og punktum), eller null.</summary>
    private async Task<MemoryItemDto?> FindSameAsync(Guid userId, string text, Guid? exceptId, CancellationToken cancellationToken)
    {
        var normalized = MemoryPrompts.Normalize(text);
        return (await memoryItems.GetAllAsync(userId, cancellationToken))
            .FirstOrDefault(x => x.Id != exceptId && MemoryPrompts.Normalize(x.Text) == normalized);
    }
}
