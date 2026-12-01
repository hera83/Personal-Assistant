using System.Net;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.OpenAiCompatible;
using api.Services.Tgi.Dtos.Server;
using api.Services.Tgi.Interfaces;

namespace api.Services.Tgi;

/// <summary>
/// Hugging Face Text Generation Inference (aiservers.md regel 20): samtale og værktøjer over Messages API'et under /v1 (arvet), versionen og
/// kontekstvinduet fra /info. Én proces serverer én model med faste grænser fra opstarten. TGI har ingen embeddings.
/// Projektet er i vedligeholdelsestilstand og arkiveret (marts 2026), så adapteren følger version 3.3.7.
/// Adressen gemmes med serverens rod, fx http://server:8080 (Docker) eller http://server:3000.
/// </summary>
public class TgiService(IHttpClientFactory httpClientFactory) : OpenAiCompatibleService(httpClientFactory), ITgiService
{
    public override string ServerType => AiServerTypes.Tgi;

    public override string DisplayName => "Hugging Face TGI";

    public override AiServerCapabilities Capabilities => AiServerCapabilities.ListModels | AiServerCapabilities.LoadedModels | AiServerCapabilities.Chat |
                                                         AiServerCapabilities.Tools | AiServerCapabilities.Version;

    protected override string OpenAiPath => "v1/";

    protected override AiServerException CreateException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null) =>
        new TgiException(statusCode, message, upstreamStatusCode);

    /// <summary>Find automatisk: GET /info (åben) med router "text-generation-router".</summary>
    public override async Task<AiServerProbeDto?> ProbeAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var root = connection with { BaseUrl = RootUrl(connection.BaseUrl) };
        var info = await ProbeJsonAsync<InfoResponseDto>(root, "info", cancellationToken);
        return info?.Router == "text-generation-router"
            ? new AiServerProbeDto { ServerType = ServerType, DisplayName = DisplayName, BaseUrl = root.BaseUrl, Version = info.Version, ModelCount = 1 }
            : null;
    }

    public override async Task<AiServerInfoDto> GetInfoAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var info = await GetJsonAsync<InfoResponseDto>(connection, "info", cancellationToken);
        return new AiServerInfoDto { Version = info.Version, ModelCount = 1 };
    }

    /// <summary>Den ene model med kontekstvinduet fra opstarten (max_total_tokens).</summary>
    public override async Task<List<AiModelDto>> ListModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var info = await GetJsonAsync<InfoResponseDto>(connection, "info", cancellationToken);
        return [new AiModelDto { Name = info.ModelId, ContextLength = info.MaxTotalTokens }];
    }

    /// <summary>Modellen er altid indlæst. VRAM oplyses ikke.</summary>
    public override async Task<List<AiLoadedModelDto>> ListLoadedModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var info = await GetJsonAsync<InfoResponseDto>(connection, "info", cancellationToken);
        return [new AiLoadedModelDto { Name = info.ModelId, ContextLength = info.MaxTotalTokens }];
    }

    public override Task<AiEmbeddingResultDto> EmbedAsync(AiServerConnection connection, AiEmbeddingRequestDto request, CancellationToken cancellationToken = default) =>
        throw NotSupported("embeddings");
}
