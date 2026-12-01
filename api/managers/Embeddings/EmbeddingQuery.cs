using api.Data.Models;
using api.Extensions;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Infrastructure.Connections;
using api.Infrastructure.Realtime;
using api.Repositories.ModelRoles.Dtos;
using api.Repositories.ModelRoles.Interfaces;

namespace api.Managers.Embeddings;

/// <summary>
/// Den fælles hjælper til embeddings (step 25): modellens nøgle, tekstens længde, kaldet til rollen Embeddings og en søgnings vektor til den
/// hybride søgning. Managers kalder den med deres egne repositories, fordi managers ikke kalder hinanden (managers.md regel 6), og et
/// repository kalder aldrig en AI-server. Uden rollen, når serveren er slået fra eller meldt nede, under en tale-samtale eller et møde
/// (VoiceActivity), og når kaldet fejler eller tager længere end Embeddings:QueryTimeoutSeconds, er der ingen vektor, og søgningen bruger
/// kun FTS5.
/// </summary>
public static class EmbeddingQuery
{
    /// <summary>Målt med embeddinggemma-2:440m på danske tekster i livetesten (step 25): relevante 0,75-0,83, urelaterede mest 0,64-0,69.</summary>
    public const double DefaultMinSimilarity = 0.72;
    public const int DefaultQueryTimeoutSeconds = 5;

    /// <summary>Den længste tekst, der laves en embedding af (tegn).</summary>
    public const int MaxTextChars = 4000;

    /// <summary>Nøglen, embeddings gemmes under: serverens id og modellens navn. En anden server eller model giver nye embeddings.</summary>
    public static string ModelKey(ModelRoleSelectionDto selection) => ModelKey(selection.AiServerId, selection.ModelName);

    public static string ModelKey(Guid serverId, string modelName) => $"{serverId:N}/{modelName}";

    /// <summary>
    /// Så mange tegn af en tekst kommer med: to tegn pr. token i rollens kontekstvindue (forsigtigt, så teksten også passer på servere, der
    /// afviser for lange tekster i stedet for at afkorte dem), mindst 500 og højst MaxTextChars.
    /// </summary>
    public static int TextChars(int contextLength) => Math.Clamp(contextLength * 2, 500, MaxTextChars);

    /// <summary>Adapteren, når rollen kan bruges: valgt, serveren er aktiv og ikke meldt nede af statusjobbet, og den kan lave embeddings.</summary>
    public static IAiServerAdapter? Adapter(ModelRoleSelectionDto? selection, AiAdapterFactory adapters)
    {
        if (selection is null || !selection.ServerIsActive || selection.ServerStatus == ConnectionStatus.Error)
        {
            return null;
        }

        var adapter = adapters.Find(selection.ServerType);
        return adapter is not null && adapter.CapabilitiesFor(selection.ServerCapabilities).HasFlag(AiServerCapabilities.Embeddings) ? adapter : null;
    }

    public static AiServerConnection Connection(ModelRoleSelectionDto selection) => new(selection.BaseUrl, selection.ApiKey, selection.RequestTimeoutSeconds);

    /// <summary>Kaldet med rollens kontekstvindue og Hold indlæst, når serveren kan bruge dem (aiservers.md regel 15).</summary>
    public static AiEmbeddingRequestDto Request(IAiServerAdapter adapter, ModelRoleSelectionDto selection, List<string> inputs)
    {
        var capabilities = adapter.CapabilitiesFor(selection.ServerCapabilities);
        return new AiEmbeddingRequestDto
        {
            Model = selection.ModelName,
            Inputs = inputs,
            ContextLength = capabilities.HasFlag(AiServerCapabilities.ContextInfo) ? selection.ContextLength : null,
            KeepAlive = capabilities.HasFlag(AiServerCapabilities.KeepLoaded) && !string.IsNullOrWhiteSpace(selection.KeepAlive) ? selection.KeepAlive : null
        };
    }

    /// <summary>
    /// En søgnings vektor med rollen Embeddings, eller null: ingen tekst, ingen rolle, en tale-samtale eller et møde i gang, en fejl eller
    /// timeout. En fejl logges som en advarsel og stopper aldrig søgningen (se Bevidste afvigelser i api/.claude/CLAUDE.md).
    /// </summary>
    public static async Task<AiQueryVectorDto?> CreateAsync(string? text, IModelRoleRepository modelRoles, AiAdapterFactory adapters,
        VoiceActivity voiceActivity, IConfiguration configuration, ILogger logger, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(text) || voiceActivity.IsActive)
        {
            return null;
        }

        var seconds = Math.Clamp(configuration.GetValue("Embeddings:QueryTimeoutSeconds", DefaultQueryTimeoutSeconds), 1, 60);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        try
        {
            // Rollevalget dekrypterer serverens nøgle og kan derfor også give ConnectionSecretException.
            var selection = await modelRoles.GetSelectionAsync(AiModelRoles.Embeddings, cancellationToken);
            var adapter = Adapter(selection, adapters);
            if (selection is null || adapter is null)
            {
                return null;
            }

            timeout.CancelAfter(TimeSpan.FromSeconds(seconds));
            var result = await adapter.EmbedAsync(Connection(selection),
                Request(adapter, selection, [text.Trim().Truncate(TextChars(selection.ContextLength))]), timeout.Token);
            if (result.Vectors is not [{ Length: > 0 } values])
            {
                logger.LogWarning("Embeddings for a search returned {Count} vectors, so the search uses only keywords", result.Vectors.Count);
                return null;
            }

            return new AiQueryVectorDto
            {
                Model = ModelKey(selection),
                Values = VectorMath.Normalize(values),
                MinSimilarity = Math.Clamp(configuration.GetValue("Embeddings:MinSimilarity", DefaultMinSimilarity), -1, 1)
            };
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Embeddings for a search took more than {Seconds} s, so the search uses only keywords", seconds);
            return null;
        }
        catch (AiServerException ex)
        {
            logger.LogWarning(ex, "Embeddings for a search failed with {StatusCode}, so the search uses only keywords", (int)ex.StatusCode);
            return null;
        }
        catch (ConnectionSecretException ex)
        {
            logger.LogWarning(ex, "Embeddings for a search failed, so the search uses only keywords");
            return null;
        }
    }
}
