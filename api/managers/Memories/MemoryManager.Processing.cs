using System.Text;
using api.Managers.Notifications;
using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Managers.Meetings;
using api.Repositories.Conversations;
using api.Repositories.MemoryItems.Dtos;
using api.Repositories.ModelRoles.Dtos;

namespace api.Managers.Memories;

/// <summary>
/// Baggrundsjobbet (MemoryWorker): resuméer og forslag til hukommelse med rollen Hukommelse, én samtale ad gangen, når den har stået stille
/// i Memory:IdleMinutes, og oprydning af midlertidige samtaler. Rollens kontekstvindue og Hold indlæst sendes med (aiservers.md regel 15).
/// Midlertidige samtaler (Gem samtalehistorik slået fra) får hverken resumé eller forslag. Forslag laves kun med Læring og hukommelse
/// slået til og kun ud fra beskederne siden sidste behandling, så et forslag, brugeren har afvist, ikke kommer igen.
/// </summary>
public partial class MemoryManager
{
    /// <summary>Den længste tid, en midlertidig samtale gemmes efter seneste besked (timer).</summary>
    public const int MaxTemporaryRetentionHours = 720;

    private const int SummaryMaxTokens = 300;
    private const int ExtractionMaxTokens = 600;

    /// <summary>Så mange af det, der allerede huskes, kommer med i prompten, så modellen ikke foreslår det igen.</summary>
    private const int MaxKnownInPrompt = 50;

    public Task<int> DeleteExpiredTemporaryAsync(CancellationToken cancellationToken = default)
    {
        var hours = Math.Clamp(configuration.GetValue("Conversations:TemporaryRetentionHours", 24), 1, MaxTemporaryRetentionHours);
        return conversations.DeleteTemporaryBeforeAsync(time.GetUtcNow().UtcDateTime.AddHours(-hours), cancellationToken);
    }

    public async Task<bool> ProcessNextAsync(CancellationToken cancellationToken = default)
    {
        var selection = await modelRoles.GetSelectionAsync(AiModelRoles.Memory, cancellationToken);
        if (selection is null || !selection.ServerIsActive)
        {
            return false;
        }

        var idle = TimeSpan.FromMinutes(Math.Max(0, configuration.GetValue("Memory:IdleMinutes", 10)));
        var pending = (await conversations.GetPendingProcessingAsync(time.GetUtcNow().UtcDateTime - idle, 1, cancellationToken)).FirstOrDefault();
        if (pending is null)
        {
            return false;
        }

        var messages = await conversations.GetMessagesAsync(pending.UserId, pending.Id, cancellationToken);

        // Til og med den nyeste besked, jobbet har set. Kommer der nye beskeder bagefter, behandles samtalen igen, når den har stået stille.
        var processedAt = messages.Count == 0 ? pending.LastMessageAt : new[] { pending.LastMessageAt, messages.Max(x => x.CreatedAt) }.Max();
        if (pending.IsTemporary)
        {
            await conversations.SetProcessedAsync(pending.UserId, pending.Id, null, processedAt, cancellationToken);
            return true;
        }

        var settings = await userSettings.GetAsync(pending.UserId, cancellationToken);
        var usable = messages.Where(x => x.Status != ConversationMessageStatus.Streaming && !string.IsNullOrWhiteSpace(x.Content)).ToList();
        var adapter = adapters.Get(selection.ServerType);
        var model = await aiServerModels.GetByIdAsync(selection.AiServerModelId, cancellationToken);
        var thinking = model?.Capabilities.Contains(AiModelCapabilities.Thinking) == true;
        var budget = MemoryPrompts.TranscriptBudgetChars(selection.ContextLength);

        string? summary = null;
        if (usable.Count > 0)
        {
            var answer = await AskAsync(adapter, selection, thinking,
                MemoryPrompts.BuildSummaryMessages(MemoryPrompts.BuildTranscript(usable, budget)), SummaryMaxTokens, cancellationToken);
            summary = MemoryPrompts.ParseSummary(answer, ConversationRepository.MaxSummaryLength);
        }

        var suggested = 0;
        var fresh = usable.Where(x => pending.ProcessedAt is null || x.CreatedAt > pending.ProcessedAt).ToList();
        if (settings.LearningAndMemory && fresh.Any(x => x.Role == ConversationRoles.User))
        {
            var existing = await memoryItems.GetAllAsync(pending.UserId, cancellationToken);
            var answer = await AskAsync(adapter, selection, thinking,
                MemoryPrompts.BuildExtractionMessages(MemoryPrompts.BuildTranscript(fresh, budget), existing.Take(MaxKnownInPrompt).Select(x => x.Text).ToList()),
                ExtractionMaxTokens, cancellationToken);
            var known = existing.Select(x => MemoryPrompts.Normalize(x.Text)).ToHashSet();
            foreach (var suggestion in MemoryPrompts.ParseSuggestions(answer))
            {
                if (!known.Add(MemoryPrompts.Normalize(suggestion.Text)))
                {
                    continue;
                }

                await memoryItems.CreateAsync(pending.UserId, new CreateMemoryItemDto
                {
                    Category = suggestion.Category,
                    Text = suggestion.Text,
                    Status = MemoryStatus.Suggested,
                    Source = MemorySource.Conversation,
                    SourceConversationId = pending.Id
                }, cancellationToken);
                suggested++;
            }
        }

        await conversations.SetProcessedAsync(pending.UserId, pending.Id, summary, processedAt, cancellationToken);
        await NotifySuggestionsAsync(pending.UserId, suggested, cancellationToken);
        logger.LogInformation("Processed conversation {ConversationId}: summary {HasSummary}, {Suggestions} memory suggestions",
            pending.Id, summary is not null, suggested);
        return true;
    }

    public async Task<bool> ProcessNextMeetingAsync(CancellationToken cancellationToken = default)
    {
        var selection = await modelRoles.GetSelectionAsync(AiModelRoles.Memory, cancellationToken);
        if (selection is null || !selection.ServerIsActive)
        {
            return false;
        }

        var pending = (await meetings.GetPendingMemoryAsync(1, cancellationToken)).FirstOrDefault();
        if (pending is null)
        {
            return false;
        }

        var settings = await userSettings.GetAsync(pending.UserId, cancellationToken);
        var meeting = await meetings.GetByIdAsync(pending.UserId, pending.MeetingId, cancellationToken);
        var said = (await transcriptSegments.GetForMeetingAsync(pending.UserId, pending.MeetingId, cancellationToken))
            .Where(x => x.Speaker == TranscriptSpeaker.Participant)
            .ToList();
        var suggested = 0;
        if (settings.LearningAndMemory && meeting is not null && said.Count > 0)
        {
            var adapter = adapters.Get(selection.ServerType);
            var model = await aiServerModels.GetByIdAsync(selection.AiServerModelId, cancellationToken);
            var thinking = model?.Capabilities.Contains(AiModelCapabilities.Thinking) == true;
            var existing = await memoryItems.GetAllAsync(pending.UserId, cancellationToken);
            var answer = await AskAsync(adapter, selection, thinking,
                MemoryPrompts.BuildMeetingExtractionMessages(meeting.Title, MeetingTexts.TranscriptLines(said, settings.AssistantName),
                    MemoryPrompts.TranscriptBudgetChars(selection.ContextLength), existing.Take(MaxKnownInPrompt).Select(x => x.Text).ToList()),
                ExtractionMaxTokens, cancellationToken);
            var known = existing.Select(x => MemoryPrompts.Normalize(x.Text)).ToHashSet();
            foreach (var suggestion in MemoryPrompts.ParseSuggestions(answer))
            {
                if (!known.Add(MemoryPrompts.Normalize(suggestion.Text)))
                {
                    continue;
                }

                // Det, deltagerne sagde, er indhold udefra: alt fra et møde er forslag, som brugeren godkender (step 13).
                await memoryItems.CreateAsync(pending.UserId, new CreateMemoryItemDto
                {
                    Category = suggestion.Category,
                    Text = suggestion.Text,
                    Status = MemoryStatus.Suggested,
                    Source = MemorySource.Meeting
                }, cancellationToken);
                suggested++;
            }
        }

        await meetings.SetMemoryProcessedAsync(pending.UserId, pending.MeetingId, time.GetUtcNow().UtcDateTime, cancellationToken);
        await NotifySuggestionsAsync(pending.UserId, suggested, cancellationToken);
        logger.LogInformation("Processed meeting {MeetingId} for memory: {Suggestions} suggestions", pending.MeetingId, suggested);
        return true;
    }

    /// <summary>Nye forslag giver højst én notifikation om dagen (dansk dato) pr. bruger (step 19).</summary>
    private async Task NotifySuggestionsAsync(Guid userId, int suggested, CancellationToken cancellationToken)
    {
        if (suggested > 0)
        {
            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(time.GetUtcNow().UtcDateTime, time.LocalTimeZone));
            await notifications.CreateAsync(NotificationTexts.MemorySuggestions(userId, today), cancellationToken);
        }
    }

    /// <summary>Ét kald til rollens model uden værktøjer og uden tænkning. Svaret samles fra strømmen.</summary>
    private static async Task<string> AskAsync(IAiServerAdapter adapter, ModelRoleSelectionDto selection, bool thinking, List<AiChatMessageDto> messages,
        int maxTokens, CancellationToken cancellationToken)
    {
        var capabilities = adapter.CapabilitiesFor(selection.ServerCapabilities);
        var request = new AiChatRequestDto
        {
            Model = selection.ModelName,
            Messages = messages,
            Temperature = 0.2,
            MaxTokens = maxTokens,
            ContextLength = capabilities.HasFlag(AiServerCapabilities.ContextInfo) ? selection.ContextLength : null,
            KeepAlive = capabilities.HasFlag(AiServerCapabilities.KeepLoaded) ? selection.KeepAlive : null,
            Think = thinking ? false : null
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
