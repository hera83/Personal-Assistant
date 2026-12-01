using api.Managers.Embeddings.Dtos;

namespace api.Managers.Embeddings.Interfaces;

/// <summary>Embeddings i baggrunden med rollen Embeddings og deres status (step 25, Documents/Embeddings.md).</summary>
public interface IEmbeddingManager
{
    /// <summary>
    /// Ét gennemløb for EmbeddingWorker: beregner og gemmer embeddings for op til EmbeddingManager.MaxPerRound tekster, der mangler en fra rollens
    /// model (på tværs af brugere). Returnerer antallet, der blev gemt. 0 uden rolle, når serveren er slået fra eller nede, og når alt er beregnet.
    /// </summary>
    Task<int> ProcessPendingAsync(CancellationToken cancellationToken = default);

    /// <summary>Hvor mange tekster pr. type der har en embedding fra rollens model, og hvor mange der er i alt (kun antal, ingen indhold).</summary>
    Task<EmbeddingStatusDto> GetStatusAsync(CancellationToken cancellationToken = default);
}
