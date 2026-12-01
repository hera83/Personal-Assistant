using api.Data.Models;
using api.Managers.Memories.Dtos;
using api.Repositories.MemoryItems.Dtos;

namespace api.Managers.Memories.Interfaces;

/// <summary>
/// Hukommelsen (step 13): siden Hukommelse, værktøjerne Husk, Søg i hukommelse og Søg i tidligere samtaler og baggrundsjobbet, der laver
/// resuméer af samtaler og forslag til hukommelse med rollen Hukommelse. Indstillingerne Gem samtalehistorik og Læring og hukommelse
/// respekteres her. Samtale-manageren henter selv hukommelsen til prompten via repositories (managers.md regel 6).
/// </summary>
public interface IMemoryManager
{
    /// <summary>Alle brugerens hukommelser og forslag, og om Læring og hukommelse er slået til.</summary>
    Task<MemoryOverviewDto> GetOverviewAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Tilføj hukommelse: gemmes godkendt med kilden User. Er det samme allerede foreslået, godkendes forslaget.</summary>
    Task<SaveMemoryResultDto> CreateAsync(Guid userId, SaveMemoryDto dto, CancellationToken cancellationToken = default);

    /// <summary>Retter tekst og kategori. Status og kilde ændres ikke.</summary>
    Task<SaveMemoryResultDto> UpdateAsync(Guid userId, Guid id, SaveMemoryDto dto, CancellationToken cancellationToken = default);

    /// <summary>Godkender et forslag, så det bruges fra nu af. null, hvis det ikke findes.</summary>
    Task<MemoryItemDto?> ApproveAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Sletter en hukommelse eller afviser et forslag.</summary>
    Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Sletter al brugerens hukommelse og alle forslag. Returnerer antallet.</summary>
    Task<int> DeleteAllAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Husk: brugeren beder assistenten huske noget. Gemmes med det samme, medmindre samtalen har fået indhold udefra: så bliver det
    /// et forslag, som brugeren skal godkende, så en mail eller en webside ikke kan plante falske minder. conversationId er null i et
    /// møde (step 15), og kilden er så Meeting.
    /// </summary>
    Task<RememberResultDto> RememberAsync(Guid userId, Guid? conversationId, bool hasExternalContent, MemoryCategory category, string text,
        CancellationToken cancellationToken = default);

    /// <summary>Søg i hukommelse: godkendte hukommelser, der passer til søgningen. Passer intet, er det de nyeste.</summary>
    Task<MemorySearchResultDto> SearchAsync(Guid userId, string query, int take, CancellationToken cancellationToken = default);

    /// <summary>Søg i tidligere samtaler: samtaler, der ikke er midlertidige, uden den, brugeren er i.</summary>
    Task<ConversationSearchResultDto> SearchConversationsAsync(Guid userId, Guid currentConversationId, string query, int take,
        CancellationToken cancellationToken = default);

    /// <summary>Baggrundsjobbet: sletter midlertidige samtaler efter Conversations:TemporaryRetentionHours. Returnerer antallet.</summary>
    Task<int> DeleteExpiredTemporaryAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Baggrundsjobbet: behandler den ældste samtale, der har stået stille i Memory:IdleMinutes (resumé og forslag til hukommelse).
    /// false, når der ikke er flere, eller når rollen Hukommelse mangler eller dens server er slået fra.
    /// </summary>
    Task<bool> ProcessNextAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Baggrundsjobbet (step 16): forslag til hukommelse fra det ældste møde med et færdigt referat, som jobbet ikke har set, med kilden
    /// Meeting og kun med Læring og hukommelse. Alt fra et møde er forslag. false, når der ikke er flere, eller rollen Hukommelse mangler.
    /// </summary>
    Task<bool> ProcessNextMeetingAsync(CancellationToken cancellationToken = default);
}
