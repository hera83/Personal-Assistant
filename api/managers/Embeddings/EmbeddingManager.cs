using System.Net;
using api.Data.Models;
using api.Extensions;
using api.Infrastructure.AiAdapters;
using api.Managers.Embeddings.Dtos;
using api.Managers.Embeddings.Interfaces;
using api.Repositories.AiServers.Interfaces;
using api.Repositories.Conversations.Interfaces;
using api.Repositories.DocumentChunks.Interfaces;
using api.Repositories.MailMessages.Interfaces;
using api.Repositories.MemoryItems.Interfaces;
using api.Repositories.ModelRoles.Dtos;
using api.Repositories.ModelRoles.Interfaces;
using api.Repositories.People.Interfaces;

namespace api.Managers.Embeddings;

/// <summary>
/// Embeddings i baggrunden (step 25). EmbeddingWorker kalder ProcessPendingAsync, som med rollen Embeddings beregner embeddings for de tekster,
/// der mangler en fra rollens model: godkendt hukommelse, personregistrets oplysninger (step 76), samtalernes resuméer, dokumenternes afsnit og
/// mails, i den rækkefølge. Hver type gemmes af sit eget repository. Skifter rollen model eller server, mangler alle tekster en embedding fra den nye, og alt beregnes igen.
/// En tekst, serveren afviser (400, 413 eller 422), gemmes uden vektor, når serveren kan beregne en anden tekst, så den ikke stopper resten.
/// Alle andre fejl går til jobbet, som venter og prøver igen.
/// </summary>
public class EmbeddingManager(
    IModelRoleRepository modelRoles,
    IAiServerRepository aiServers,
    IMemoryItemRepository memoryItems,
    IPersonRepository people,
    IConversationRepository conversations,
    IDocumentChunkRepository documentChunks,
    IMailMessageRepository mailMessages,
    AiAdapterFactory adapters,
    ILogger<EmbeddingManager> logger) : IEmbeddingManager
{
    /// <summary>Så mange tekster sendes i ét kald.</summary>
    public const int BatchSize = 16;

    /// <summary>Så mange tekster beregnes højst pr. gennemløb. Jobbet fortsætter med det samme, når alle blev gemt.</summary>
    public const int MaxPerRound = 256;

    /// <summary>En kort tekst, der viser, om serveren overhovedet kan lave embeddings, når den afviser alle teksterne.</summary>
    private const string ProbeText = "Test af embeddings.";

    private sealed record Source(
        string Type,
        Func<string, int, int, CancellationToken, Task<List<(Guid Id, string Text)>>> GetPendingAsync,
        Func<string, int, IReadOnlyList<(Guid Id, string Text, float[] Vector)>, CancellationToken, Task<int>> SaveAsync,
        Func<string, CancellationToken, Task<(int Done, int Total)>> CountAsync);

    private Source[] Sources() =>
    [
        new(EmbeddingTypes.Memory, memoryItems.GetPendingEmbeddingsAsync, memoryItems.SaveEmbeddingsAsync, memoryItems.CountEmbeddingsAsync),
        new(EmbeddingTypes.People, people.GetPendingEmbeddingsAsync, people.SaveEmbeddingsAsync, people.CountEmbeddingsAsync),
        new(EmbeddingTypes.Conversations, conversations.GetPendingEmbeddingsAsync, conversations.SaveEmbeddingsAsync, conversations.CountEmbeddingsAsync),
        new(EmbeddingTypes.Documents, documentChunks.GetPendingEmbeddingsAsync, documentChunks.SaveEmbeddingsAsync, documentChunks.CountEmbeddingsAsync),
        new(EmbeddingTypes.Mails, mailMessages.GetPendingEmbeddingsAsync, mailMessages.SaveEmbeddingsAsync, mailMessages.CountEmbeddingsAsync)
    ];

    public async Task<int> ProcessPendingAsync(CancellationToken cancellationToken = default)
    {
        var selection = await modelRoles.GetSelectionAsync(AiModelRoles.Embeddings, cancellationToken);
        var adapter = EmbeddingQuery.Adapter(selection, adapters);
        if (selection is null || adapter is null)
        {
            return 0;
        }

        var model = EmbeddingQuery.ModelKey(selection);
        var maxChars = EmbeddingQuery.TextChars(selection.ContextLength);
        var embedded = 0;
        var saved = 0;
        foreach (var source in Sources())
        {
            while (embedded < MaxPerRound)
            {
                var pending = await source.GetPendingAsync(model, maxChars, Math.Min(BatchSize, MaxPerRound - embedded), cancellationToken);
                if (pending.Count == 0)
                {
                    break;
                }

                var vectors = await EmbedAsync(adapter, selection, pending, cancellationToken);
                var count = await source.SaveAsync(model, maxChars, vectors, cancellationToken);
                embedded += pending.Count;
                saved += count;

                // Er en tekst ændret, mens den blev beregnet, er den der stadig og beregnes i næste gennemløb. Er intet gemt, stopper typen her.
                if (count == 0 || pending.Count < BatchSize)
                {
                    break;
                }
            }
        }

        if (saved > 0)
        {
            logger.LogInformation("Embeddings: saved {Count} vectors with {Model}", saved, selection.ModelName);
        }

        return saved;
    }

    public async Task<EmbeddingStatusDto> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        // Rollen og serveren uden at dekryptere nøglen, som statusfeltet: siden Modelroller skal også virke, når nøglen ikke kan læses.
        var role = (await modelRoles.GetAllAsync(cancellationToken)).FirstOrDefault(x => x.Role == AiModelRoles.Embeddings);
        var server = role is null ? null : await aiServers.GetByIdAsync(role.AiServerId, cancellationToken);
        if (role is null || server is null)
        {
            return new EmbeddingStatusDto();
        }

        var adapter = adapters.Find(server.ServerType);
        var model = EmbeddingQuery.ModelKey(server.Id, role.ModelName);
        var types = new List<EmbeddingTypeStatusDto>();
        foreach (var source in Sources())
        {
            var (done, total) = await source.CountAsync(model, cancellationToken);
            types.Add(new EmbeddingTypeStatusDto { Type = source.Type, Done = done, Total = total });
        }

        return new EmbeddingStatusDto
        {
            HasRole = true,
            ModelName = role.ModelName,
            Available = server.IsActive && server.LastStatus != ConnectionStatus.Error &&
                        adapter?.CapabilitiesFor(server.DetectedCapabilities).HasFlag(AiServerCapabilities.Embeddings) == true,
            Done = types.Sum(x => x.Done),
            Total = types.Sum(x => x.Total),
            Types = types
        };
    }

    /// <summary>Teksternes vektorer. Tomme tekster og tekster, serveren afviser, får en tom vektor, som aldrig ligner noget.</summary>
    private async Task<List<(Guid Id, string Text, float[] Vector)>> EmbedAsync(IAiServerAdapter adapter, ModelRoleSelectionDto selection,
        List<(Guid Id, string Text)> pending, CancellationToken cancellationToken)
    {
        var result = pending.Where(x => string.IsNullOrWhiteSpace(x.Text)).Select(x => (x.Id, x.Text, Vector: Array.Empty<float>())).ToList();
        var texts = pending.Where(x => !string.IsNullOrWhiteSpace(x.Text)).ToList();
        if (texts.Count == 0)
        {
            return result;
        }

        try
        {
            var vectors = await CallAsync(adapter, selection, texts.Select(x => x.Text).ToList(), cancellationToken);
            result.AddRange(texts.Select((x, i) => (x.Id, x.Text, VectorMath.Normalize(vectors[i]))));
            return result;
        }
        catch (AiServerException ex) when (IsRejectedText(ex))
        {
            logger.LogWarning("The server for Embeddings rejected {Count} texts with {StatusCode}, so they are sent one at a time", texts.Count, (int)ex.StatusCode);
        }

        // Én tekst ad gangen viser, hvilke serveren afviser.
        var rejected = new List<(Guid Id, string Text)>();
        foreach (var text in texts)
        {
            try
            {
                var vectors = await CallAsync(adapter, selection, [text.Text], cancellationToken);
                result.Add((text.Id, text.Text, VectorMath.Normalize(vectors[0])));
            }
            catch (AiServerException ex) when (IsRejectedText(ex))
            {
                rejected.Add(text);
            }
        }

        // Afviser serveren dem alle, skal den kunne beregne en kort tekst, før de gemmes uden vektor. Ellers er det serveren, der fejler,
        // og fejlen går til jobbet, så teksterne prøves igen senere.
        if (rejected.Count == texts.Count)
        {
            await CallAsync(adapter, selection, [ProbeText], cancellationToken);
        }

        foreach (var text in rejected)
        {
            logger.LogWarning("The server for Embeddings rejected a text of {Chars} characters, so it is saved without a vector", text.Text.Length);
            result.Add((text.Id, text.Text, []));
        }

        return result;
    }

    private static async Task<List<float[]>> CallAsync(IAiServerAdapter adapter, ModelRoleSelectionDto selection, List<string> inputs,
        CancellationToken cancellationToken)
    {
        var result = await adapter.EmbedAsync(EmbeddingQuery.Connection(selection), EmbeddingQuery.Request(adapter, selection, inputs), cancellationToken);
        if (result.Vectors.Count != inputs.Count || result.Vectors.Any(x => x.Length == 0))
        {
            throw new AiServerException(HttpStatusCode.BadGateway,
                $"Serveren til rollen Embeddings gav {result.Vectors.Count} vektorer for {inputs.Count} tekster.");
        }

        return result.Vectors;
    }

    /// <summary>Serveren afviste teksten (fx for lang eller med tegn, modellen ikke kan), ikke kaldet eller nøglen.</summary>
    private static bool IsRejectedText(AiServerException exception) =>
        exception.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.RequestEntityTooLarge or HttpStatusCode.UnprocessableEntity;
}
