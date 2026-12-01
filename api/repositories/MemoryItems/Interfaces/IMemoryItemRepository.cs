using api.Infrastructure.AiAdapters.Dtos;
using api.Repositories.MemoryItems.Dtos;

namespace api.Repositories.MemoryItems.Interfaces;

/// <summary>Det, assistenten husker om brugeren (step 13). Alle metoder filtrerer på brugeren.</summary>
public interface IMemoryItemRepository
{
    /// <summary>Alle brugerens hukommelser og forslag, senest rettet først.</summary>
    Task<List<MemoryItemDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<MemoryItemDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<MemoryItemDto> CreateAsync(Guid userId, CreateMemoryItemDto dto, CancellationToken cancellationToken = default);

    /// <summary>Ret tekst og kategori. null, hvis den ikke findes. En ny tekst fjerner embeddingen, så den beregnes igen (step 25).</summary>
    Task<MemoryItemDto?> UpdateAsync(Guid userId, Guid id, UpdateMemoryItemDto dto, CancellationToken cancellationToken = default);

    /// <summary>Godkender et forslag. null, hvis det ikke findes.</summary>
    Task<MemoryItemDto?> ApproveAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Sletter alle brugerens hukommelser og forslag og deres rækker i søgeindekset. Returnerer antallet.</summary>
    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Godkendte hukommelser (eller også forslag), der passer til teksten, bedste først: FTS5 og, med en vektor, også embeddings slået sammen med
    /// Reciprocal Rank Fusion (step 25).
    /// </summary>
    Task<List<MemoryItemDto>> SearchAsync(Guid userId, string text, int take, bool approvedOnly = true, AiQueryVectorDto? vector = null,
        CancellationToken cancellationToken = default);

    /// <summary>Godkendte hukommelser uden embedding fra modellen på tværs af brugere (EmbeddingWorker), nyeste først, med teksten til embeddingen.</summary>
    Task<List<(Guid Id, string Text)>> GetPendingEmbeddingsAsync(string model, int maxChars, int take, CancellationToken cancellationToken = default);

    /// <summary>Gemmer vektorerne for godkendte hukommelser, der stadig har samme tekst, og erstatter en ældre vektor. Antallet, der blev gemt.</summary>
    Task<int> SaveEmbeddingsAsync(string model, int maxChars, IReadOnlyList<(Guid Id, string Text, float[] Vector)> vectors,
        CancellationToken cancellationToken = default);

    /// <summary>Antallet af godkendte hukommelser med en embedding fra modellen og i alt.</summary>
    Task<(int Done, int Total)> CountEmbeddingsAsync(string model, CancellationToken cancellationToken = default);

    /// <summary>De nyeste godkendte hukommelser, senest rettet først (prompten og Søg i hukommelse uden træffere).</summary>
    Task<List<MemoryItemDto>> GetApprovedAsync(Guid userId, int take, CancellationToken cancellationToken = default);
}
