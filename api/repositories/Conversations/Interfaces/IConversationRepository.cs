using api.Infrastructure.AiAdapters.Dtos;
using api.Repositories.Conversations.Dtos;

namespace api.Repositories.Conversations.Interfaces;

/// <summary>Samtaler og deres beskeder. Alle metoder filtrerer på brugeren (api/.claude/CLAUDE.md).</summary>
public interface IConversationRepository
{
    Task<ConversationDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<ConversationDto> CreateAsync(Guid userId, CreateConversationDto dto, CancellationToken cancellationToken = default);

    /// <summary>Samtalens beskeder i rækkefølge. Tom, hvis samtalen ikke findes eller tilhører en anden.</summary>
    Task<List<ConversationMessageDto>> GetMessagesAsync(Guid userId, Guid conversationId, CancellationToken cancellationToken = default);

    /// <summary>Gemmer en besked og opdaterer samtalens seneste besked. null, hvis samtalen ikke tilhører brugeren.</summary>
    Task<ConversationMessageDto?> AddMessageAsync(Guid userId, CreateConversationMessageDto dto, CancellationToken cancellationToken = default);

    /// <summary>Gemmer assistentens færdige, stoppede eller fejlede svar. false, hvis beskeden ikke findes.</summary>
    Task<bool> CompleteMessageAsync(Guid userId, Guid messageId, CompleteConversationMessageDto dto, CancellationToken cancellationToken = default);

    /// <summary>Markerer, at samtalen har fået indhold udefra (tools.md regel 11). Det kan ikke fjernes igen. false, hvis samtalen ikke findes.</summary>
    Task<bool> MarkExternalContentAsync(Guid userId, Guid conversationId, CancellationToken cancellationToken = default);

    /// <summary>Sletter alle brugerens samtaler med beskeder og deres rækker i søgeindeksene. Returnerer antallet af samtaler.</summary>
    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Historikken: samtaler, der ikke er midlertidige og har beskeder, nyeste først (højst MaxPageSize ad gangen). Uden includeProjects kun
    /// samtaler uden for projekter (siden Samtaler, step 67).
    /// </summary>
    Task<ConversationHistoryDto> GetHistoryAsync(Guid userId, int skip, int take, bool includeProjects = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sletter brugerens samtaler uden for projekter (også midlertidige) med beskeder og søgeindeks (Slet alle på siden Samtaler, step 67).
    /// Returnerer antallet af samtaler.
    /// </summary>
    Task<int> DeleteAllOutsideProjectsAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Samtaler, der ikke er midlertidige, hvor beskederne, titlen eller resuméet passer til teksten (FTS5, bedste først), med det
    /// bedste uddrag. Med en vektor også samtalernes embeddings (titel og resumé) slået sammen med Reciprocal Rank Fusion (step 25).
    /// excludeConversationId springes over (samtalen, brugeren er i).
    /// </summary>
    Task<List<ConversationHitDto>> SearchAsync(Guid userId, string text, int take, Guid? excludeConversationId = null, AiQueryVectorDto? vector = null,
        CancellationToken cancellationToken = default);

    /// <summary>Samtaler med resumé uden embedding fra modellen på tværs af brugere (EmbeddingWorker), nyeste først, med teksten til embeddingen.</summary>
    Task<List<(Guid Id, string Text)>> GetPendingEmbeddingsAsync(string model, int maxChars, int take, CancellationToken cancellationToken = default);

    /// <summary>Gemmer vektorerne for samtaler, der stadig har samme titel og resumé, og erstatter en ældre vektor. Antallet, der blev gemt.</summary>
    Task<int> SaveEmbeddingsAsync(string model, int maxChars, IReadOnlyList<(Guid Id, string Text, float[] Vector)> vectors,
        CancellationToken cancellationToken = default);

    /// <summary>Antallet af samtaler med resumé, der har en embedding fra modellen, og i alt.</summary>
    Task<(int Done, int Total)> CountEmbeddingsAsync(string model, CancellationToken cancellationToken = default);

    /// <summary>Sletter én samtale med beskeder og søgeindeks. false, hvis den ikke findes eller tilhører en anden.</summary>
    Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Knytter samtalen til et projekt eller fjerner tilknytningen (null) (step 18). Kalderen har tjekket, at projektet er brugerens. false,
    /// når samtalen ikke findes. En midlertidig samtale kan også høre til et projekt (step 67), men slettes stadig efter tiden.
    /// </summary>
    Task<bool> SetProjectAsync(Guid userId, Guid id, Guid? projectId, CancellationToken cancellationToken = default);

    /// <summary>Projektets samtaler i historikken, nyeste først (step 18).</summary>
    Task<List<ConversationListItemDto>> GetForProjectAsync(Guid userId, Guid projectId, int take, CancellationToken cancellationToken = default);

    /// <summary>Antallet af samtaler i historikken pr. projekt (step 18).</summary>
    Task<Dictionary<Guid, int>> CountByProjectAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Baggrundsjobbet (på tværs af brugere): samtaler, hvis seneste besked er ældre end idleBefore og ikke er behandlet endnu
    /// (resumé og forslag til hukommelse), ældste først.
    /// </summary>
    Task<List<PendingConversationDto>> GetPendingProcessingAsync(DateTime idleBefore, int take, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gemmer, at samtalen er behandlet til og med processedAt, og resuméet, når det er sat. Et nyt resumé fjerner samtalens embedding, så den
    /// beregnes igen (step 25). false, hvis den ikke findes.
    /// </summary>
    Task<bool> SetProcessedAsync(Guid userId, Guid id, string? summary, DateTime processedAt, CancellationToken cancellationToken = default);

    /// <summary>
    /// Samtaler i et projekt, der gemmes (ikke midlertidige), med beskeder efter BriefProcessedAt, og som har stået stille siden idleBefore,
    /// den, der har ventet længst, først (step 70, på tværs af brugere).
    /// </summary>
    Task<List<PendingProjectBriefDto>> GetPendingBriefsAsync(DateTime idleBefore, int take, CancellationToken cancellationToken = default);

    /// <summary>Husker den nyeste besked, baggrundsjobbet har set i samtalen til projektet. false, når samtalen ikke længere hører til projektet.</summary>
    Task<bool> SetBriefProcessedAsync(Guid userId, Guid id, Guid projectId, DateTime processedAt, CancellationToken cancellationToken = default);

    /// <summary>Baggrundsjobbet: sletter midlertidige samtaler, hvis seneste besked er ældre end before. Returnerer antallet.</summary>
    Task<int> DeleteTemporaryBeforeAsync(DateTime before, CancellationToken cancellationToken = default);
}
