using api.Data.Models;
using api.Extensions;
using api.Infrastructure.AiAdapters.Dtos;
using api.Managers.Memories;
using api.Repositories.UserSettings.Dtos;
using api.Tools.ConversationSearching;
using api.Tools.MemorySearching;
using api.Tools.Remembering;

namespace api.Managers.Conversations;

/// <summary>
/// Hukommelsen i samtalen (step 13). Med Læring og hukommelse kommer brugerens godkendte hukommelser med i konteksten før brugerens besked (ca. 10 % af
/// kontekstvinduet): dem, der passer til beskeden, først, så præferencerne og så de nyeste. Med Gem samtalehistorik også de tidligere
/// samtaler, der passer bedst til beskeden (ca. 10 %), som data og ikke instrukser. Forslag bruges aldrig. Tidligere samtaler med
/// indhold udefra kommer ikke med af sig selv: så ville en ny samtale få indhold udefra og kræve bekræftelse (tools.md regel 11), og
/// en webside fra en gammel samtale kunne styre en ny. De kan findes med Søg i tidligere samtaler, som giver indhold udefra.
/// Hentes direkte fra repositories, fordi managers ikke kalder hinanden (managers.md regel 6). Hukommelsesværktøjerne følger samme
/// indstillinger.
/// </summary>
public partial class ConversationManager
{
    /// <summary>Så mange hukommelser kommer højst med i konteksten før brugerens besked.</summary>
    public const int MaxPromptMemories = 30;

    /// <summary>Så mange tidligere samtaler kommer højst med i konteksten før brugerens besked.</summary>
    public const int MaxPromptConversations = 2;

    /// <summary>Resuméet eller uddraget af en tidligere samtale afkortes til så mange tegn.</summary>
    private const int PromptConversationChars = 500;

    private static readonly string[] MemoryToolNames = [RememberTool.ToolName, MemorySearchTool.ToolName, ConversationSearchTool.ToolName];

    /// <summary>
    /// Værktøjer, der er slået fra med brugerens indstillinger: alle hukommelsens og personregistrets (step 75) uden Læring og hukommelse, søgning i
    /// samtaler uden historik.
    /// </summary>
    private static HashSet<string> HiddenTools(UserSettingDto settings) =>
        !settings.LearningAndMemory ? [.. MemoryToolNames, .. PeopleToolNames]
        : !settings.SaveConversationHistory ? [ConversationSearchTool.ToolName]
        : [];

    private async Task<string> MemoryContextAsync(Guid userId, Guid? conversationId, string? question, UserSettingDto settings, int contextLength,
        AiQueryVectorDto? vector, bool previousConversations, CancellationToken cancellationToken)
    {
        if (!settings.LearningAndMemory)
        {
            return string.Empty;
        }

        var matches = string.IsNullOrWhiteSpace(question) ? [] : await memoryItems.SearchAsync(userId, question, MaxPromptMemories, true, vector, cancellationToken);
        var newest = await memoryItems.GetApprovedAsync(userId, MaxPromptMemories * 2, cancellationToken);
        var memories = new List<(string Category, string Text)>();
        var budget = ConversationPromptBuilder.MemoryBudgetChars(contextLength);
        foreach (var item in matches.Concat(newest.Where(x => x.Category == MemoryCategory.Preferences)).Concat(newest).DistinctBy(x => x.Id).Take(MaxPromptMemories))
        {
            if (item.Text.Length > budget)
            {
                break;
            }

            budget -= item.Text.Length;
            memories.Add((MemoryPrompts.CategoryName(item.Category), item.Text));
        }

        var previous = new List<(string Date, string Title, string Text)>();
        if (previousConversations && settings.SaveConversationHistory && !string.IsNullOrWhiteSpace(question))
        {
            var historyBudget = ConversationPromptBuilder.HistoryBudgetChars(contextLength);
            var hits = await conversations.SearchAsync(userId, question, MaxPromptConversations * 3, conversationId, vector, cancellationToken);
            foreach (var hit in hits.Where(x => !x.HasExternalContent).Take(MaxPromptConversations))
            {
                var content = (hit.Summary ?? hit.Excerpt ?? string.Empty).ToExcerpt(PromptConversationChars);
                if (content.Length == 0 || content.Length > historyBudget)
                {
                    continue;
                }

                historyBudget -= content.Length;
                previous.Add((MemoryPrompts.DanishDate(hit.LastMessageAt, TimeZoneInfo.Local), hit.Title, content));
            }
        }

        return ConversationPromptBuilder.BuildMemoryContext(memories, previous);
    }
}
