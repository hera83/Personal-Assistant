using System.Net;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.OpenAiCompatible;
using api.Services.OpenAiCompatible.Dtos.Chat;
using api.Services.Vllm.Dtos.Models;
using api.Services.Vllm.Dtos.Server;
using api.Services.Vllm.Interfaces;

namespace api.Services.Vllm;

/// <summary>
/// vLLM (aiservers.md regel 20): samtale, værktøjer og embeddings over det OpenAI-kompatible API under /v1 (arvet), versionen fra /version
/// og modellen med det kontekstvindue, serveren er startet med (max_model_len). Én proces serverer én model, der altid er indlæst,
/// så modeller kan hverken indlæses, fjernes, hentes eller slettes fra appen. Værktøjer kræver, at serveren er startet med
/// --enable-auto-tool-choice og --tool-call-parser. Ellers svarer den 400, hvilket Test modeller viser.
/// Adressen gemmes med serverens rod, fx http://server:8000.
/// </summary>
public class VllmService(IHttpClientFactory httpClientFactory) : OpenAiCompatibleService(httpClientFactory), IVllmService
{
    public override string ServerType => AiServerTypes.Vllm;

    public override string DisplayName => "vLLM";

    public override AiServerCapabilities Capabilities => AiServerCapabilities.ListModels | AiServerCapabilities.LoadedModels | AiServerCapabilities.Chat |
                                                         AiServerCapabilities.Embeddings | AiServerCapabilities.Tools | AiServerCapabilities.Version;

    protected override string OpenAiPath => "v1/";

    protected override AiServerException CreateException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null) =>
        new VllmException(statusCode, message, upstreamStatusCode);

    /// <summary>
    /// Find automatisk: GET /version (altid åben) og modellerne med owned_by "vllm". Kræver serveren en nøgle, som ikke er skrevet ind,
    /// genkendes den på Prometheus-serierne "vllm:" på /metrics, som også er åben.
    /// </summary>
    public override async Task<AiServerProbeDto?> ProbeAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var root = connection with { BaseUrl = RootUrl(connection.BaseUrl) };
        var version = await ProbeJsonAsync<VersionResponseDto>(root, "version", cancellationToken);
        if (string.IsNullOrWhiteSpace(version?.Version))
        {
            return null;
        }

        var models = await ProbeGetAsync<ModelsResponseDto>(root, OpenAiPath + "models", cancellationToken);
        var isVllm = models switch
        {
            { Body: { } list } => list.Data.Any(x => x.OwnedBy == "vllm"),
            { StatusCode: HttpStatusCode.Unauthorized } => (await ProbeTextAsync(root, "metrics", cancellationToken))?.Contains("vllm:", StringComparison.Ordinal) == true,
            _ => false
        };

        return isVllm
            ? new AiServerProbeDto { ServerType = ServerType, DisplayName = DisplayName, BaseUrl = root.BaseUrl, Version = version.Version, ModelCount = models?.Body?.Data.Count }
            : null;
    }

    public override async Task<AiServerInfoDto> GetInfoAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var version = await GetJsonAsync<VersionResponseDto>(connection, "version", cancellationToken);
        var models = await GetJsonAsync<ModelsResponseDto>(connection, OpenAiPath + "models", cancellationToken);
        return new AiServerInfoDto { Version = version.Version, ModelCount = models.Data.Count };
    }

    /// <summary>Basismodellen og evt. LoRA-adaptere. En adapter har basismodellens kontekstvindue. vLLM oplyser hverken størrelse eller evner.</summary>
    public override async Task<List<AiModelDto>> ListModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var models = (await GetJsonAsync<ModelsResponseDto>(connection, OpenAiPath + "models", cancellationToken)).Data;
        return models.Select(x => new AiModelDto { Name = x.Id, ContextLength = ContextLength(x, models) }).OrderBy(x => x.Name).ToList();
    }

    /// <summary>Alle modeller er indlæst, så længe serveren kører. VRAM oplyses ikke.</summary>
    public override async Task<List<AiLoadedModelDto>> ListLoadedModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var models = (await GetJsonAsync<ModelsResponseDto>(connection, OpenAiPath + "models", cancellationToken)).Data;
        return models.Select(x => new AiLoadedModelDto { Name = x.Id, ContextLength = ContextLength(x, models) }).ToList();
    }

    /// <summary>Tænkning slås fra med skabelonens enable_thinking (fx Qwen3), når samtalen beder om det.</summary>
    protected override void PrepareChatRequest(ChatCompletionRequestDto body, AiChatRequestDto request)
    {
        if (request.Think == false)
        {
            body.ChatTemplateKwargs = new Dictionary<string, object> { ["enable_thinking"] = false };
        }
    }

    private static int? ContextLength(ModelItemDto model, List<ModelItemDto> models) =>
        model.MaxModelLen ?? models.FirstOrDefault(x => x.Id == model.Parent)?.MaxModelLen;
}
