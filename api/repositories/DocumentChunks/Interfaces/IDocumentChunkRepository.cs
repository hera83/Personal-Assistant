using api.Infrastructure.AiAdapters.Dtos;
using api.Repositories.DocumentChunks.Dtos;

namespace api.Repositories.DocumentChunks.Interfaces;

/// <summary>Afsnittene af filerne, søgningen i dem med FTS5 og embeddings og afsnittenes embeddings (Documents/DocumentChunks.md).</summary>
public interface IDocumentChunkRepository
{
    Task ReplaceForFileAsync(Guid userId, Guid fileId, IReadOnlyList<NewDocumentChunkDto> chunks, CancellationToken cancellationToken = default);

    /// <summary>De bedste afsnit: FTS5 og, med en vektor, også embeddings slået sammen med Reciprocal Rank Fusion (step 25).</summary>
    Task<List<DocumentChunkHitDto>> SearchAsync(Guid userId, string text, int take, AiQueryVectorDto? vector = null, CancellationToken cancellationToken = default);

    /// <summary>Som SearchAsync, men kun afsnit fra filer i mapperne (fx et projekts mappe med undermapper, step 18).</summary>
    Task<List<DocumentChunkHitDto>> SearchInFoldersAsync(Guid userId, string text, IReadOnlyCollection<Guid> folderIds, int take,
        AiQueryVectorDto? vector = null, CancellationToken cancellationToken = default);

    /// <summary>Afsnit uden embedding fra modellen på tværs af brugere (EmbeddingWorker), nyeste først, med teksten til embeddingen.</summary>
    Task<List<(Guid Id, string Text)>> GetPendingEmbeddingsAsync(string model, int maxChars, int take, CancellationToken cancellationToken = default);

    /// <summary>Gemmer vektorerne for afsnit, der stadig findes med samme tekst, og erstatter en ældre vektor. Antallet, der blev gemt.</summary>
    Task<int> SaveEmbeddingsAsync(string model, int maxChars, IReadOnlyList<(Guid Id, string Text, float[] Vector)> vectors,
        CancellationToken cancellationToken = default);

    /// <summary>Antallet af afsnit med en embedding fra modellen og i alt (uden filer i papirkurven).</summary>
    Task<(int Done, int Total)> CountEmbeddingsAsync(string model, CancellationToken cancellationToken = default);

    Task<DocumentChunkDto?> GetAsync(Guid userId, Guid fileId, int ordinal, CancellationToken cancellationToken = default);

    Task<int> CountForFileAsync(Guid userId, Guid fileId, CancellationToken cancellationToken = default);

    Task<int> DeleteForFileAsync(Guid userId, Guid fileId, CancellationToken cancellationToken = default);

    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
