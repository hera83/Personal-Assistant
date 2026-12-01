using System.Net;
using System.Runtime.CompilerServices;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.LmStudio.Dtos.Models;
using api.Services.LmStudio.Dtos.Server;
using api.Services.LmStudio.Interfaces;
using api.Services.OpenAiCompatible;
using api.Services.OpenAiCompatible.Dtos.Chat;

namespace api.Services.LmStudio;

/// <summary>
/// LM Studio (aiservers.md regel 20): samtale, værktøjer og embeddings over det OpenAI-kompatible API under /v1 (arvet) og modellerne,
/// indlæsning med kontekstvindue, fjernelse og download over LM Studio's REST API v1 (/api/v1, LM Studio 0.4 og nyere, se LmStudioService.Models.cs).
/// Kontekstvinduet kan kun sættes, når modellen indlæses. Derfor sørger adapteren før hver samtale og embedding for, at modellen er indlæst
/// med rollens kontekstvindue (kapabiliteten ContextInfo). Det forhindrer også, at LM Studio stille bruger en anden model, når kun én er indlæst.
/// LM Studio oplyser ikke sin version over HTTP. Uden REST API v1 bruges kun det OpenAI-kompatible API (aiservers.md regel 21).
/// Adressen gemmes med serverens rod, fx http://server:1234.
/// </summary>
public partial class LmStudioService(IHttpClientFactory httpClientFactory) : OpenAiCompatibleService(httpClientFactory), ILmStudioService
{
    private const AiServerCapabilities OpenAiOnly = AiServerCapabilities.ListModels | AiServerCapabilities.Chat | AiServerCapabilities.Embeddings | AiServerCapabilities.Tools;

    public override string ServerType => AiServerTypes.LmStudio;

    public override string DisplayName => "LM Studio";

    public override AiServerCapabilities Capabilities => OpenAiOnly | AiServerCapabilities.LoadedModels | AiServerCapabilities.ContextInfo |
                                                         AiServerCapabilities.LoadModel | AiServerCapabilities.UnloadModel | AiServerCapabilities.PullModel;

    protected override string OpenAiPath => "v1/";

    protected override AiServerException CreateException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null) =>
        new LmStudioException(statusCode, message, upstreamStatusCode);

    /// <summary>
    /// Find automatisk: GET /lmstudio-greeting svarer {"lmstudio": true}. Kræver serveren en nøgle, svarer /api/v1/models 401 med koden invalid_api_key.
    /// LM Studio svarer 200 på ukendte stier, så det er altid body'en, der afgør det.
    /// </summary>
    public override async Task<AiServerProbeDto?> ProbeAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var root = connection with { BaseUrl = RootUrl(connection.BaseUrl) };
        var greeting = await ProbeJsonAsync<GreetingResponseDto>(root, "lmstudio-greeting", cancellationToken);
        var models = await ProbeGetAsync<ModelsResponseDto>(root, "api/v1/models", cancellationToken);
        var needsKey = models is { StatusCode: HttpStatusCode.Unauthorized } &&
                       models.Text.Contains("invalid_api_key", StringComparison.Ordinal) && models.Text.Contains("LM Studio", StringComparison.Ordinal);
        if (greeting?.Lmstudio != true && !needsKey)
        {
            return null;
        }

        return new AiServerProbeDto { ServerType = ServerType, DisplayName = DisplayName, BaseUrl = root.BaseUrl, ModelCount = models?.Body?.Models?.Count };
    }

    /// <summary>LM Studio har ingen version over HTTP. Det, serveren kan, afgøres af, om REST API v1 findes (LM Studio 0.4 og nyere).</summary>
    public override async Task<AiServerInfoDto> GetInfoAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var models = await GetJsonAsync<ModelsResponseDto>(connection, "api/v1/models", cancellationToken);
        if (models.Models is not null)
        {
            return new AiServerInfoDto { ModelCount = models.Models.Count };
        }

        var openAiModels = await base.ListModelsAsync(connection, cancellationToken);
        return new AiServerInfoDto
        {
            ModelCount = openAiModels.Count,
            Capabilities = OpenAiOnly,
            Note = "Serveren har ikke LM Studio's REST API v1, så kun det OpenAI-kompatible API bruges. Opdatér til LM Studio 0.4 eller nyere " +
                   "for at indlæse og hente modeller fra appen."
        };
    }

    /// <summary>Modellen indlæses med rollens kontekstvindue, før samtalen sendes.</summary>
    public override async IAsyncEnumerable<AiChatChunkDto> ChatStreamAsync(AiServerConnection connection, AiChatRequestDto request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await EnsureLoadedAsync(connection, request.Model, request.ContextLength, cancellationToken);
        await foreach (var chunk in base.ChatStreamAsync(connection, request, cancellationToken))
        {
            yield return chunk;
        }
    }

    public override async Task<AiEmbeddingResultDto> EmbedAsync(AiServerConnection connection, AiEmbeddingRequestDto request, CancellationToken cancellationToken = default)
    {
        await EnsureLoadedAsync(connection, request.Model, request.ContextLength, cancellationToken);
        return await base.EmbedAsync(connection, request, cancellationToken);
    }

    /// <summary>
    /// Tænkning slås fra med reasoning_effort "none" (LM Studio 0.4.8 og nyere). chat_template_kwargs ignoreres af LM Studio.
    /// Om det virker, afhænger af modellens skabelon.
    /// </summary>
    protected override void PrepareChatRequest(ChatCompletionRequestDto body, AiChatRequestDto request)
    {
        if (request.Think == false)
        {
            body.ReasoningEffort = "none";
        }
    }
}
