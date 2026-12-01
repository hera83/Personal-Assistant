using System.Net;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.KoboldCpp.Dtos.Server;
using api.Services.KoboldCpp.Interfaces;
using api.Services.OpenAiCompatible;
using api.Services.OpenAiCompatible.Dtos.Chat;
using api.Services.OpenAiCompatible.Dtos.Models;

namespace api.Services.KoboldCpp;

/// <summary>
/// KoboldCpp (aiservers.md regel 20): samtale, værktøjer og embeddings over det OpenAI-kompatible API under /v1 (arvet), versionen fra
/// /.well-known/serviceinfo og kontekstvinduet fra /api/extra/true_max_context_length. Én tekstmodel pr. proces, valgt ved opstarten.
/// KoboldCpp kan kalde værktøjer med alle modeller (indbygget efterligning eller --jinja). Adressen gemmes med serverens rod, fx http://server:5001.
/// </summary>
public class KoboldCppService(IHttpClientFactory httpClientFactory) : OpenAiCompatibleService(httpClientFactory), IKoboldCppService
{
    public override string ServerType => AiServerTypes.KoboldCpp;

    public override string DisplayName => "KoboldCpp";

    public override AiServerCapabilities Capabilities => AiServerCapabilities.ListModels | AiServerCapabilities.LoadedModels | AiServerCapabilities.Chat |
                                                         AiServerCapabilities.Embeddings | AiServerCapabilities.Tools | AiServerCapabilities.Version;

    protected override string OpenAiPath => "v1/";

    protected override AiServerException CreateException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null) =>
        new KoboldCppException(statusCode, message, upstreamStatusCode);

    /// <summary>
    /// Find automatisk: /.well-known/serviceinfo med software.name "KoboldCpp" (altid åben). TabbyAPI svarer også som KoboldCpp på
    /// /api/extra/version, når dens Kobold-API er slået til, men har sit eget navn i serviceinfo.
    /// </summary>
    public override async Task<AiServerProbeDto?> ProbeAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var root = connection with { BaseUrl = RootUrl(connection.BaseUrl) };
        var info = await ProbeJsonAsync<ServiceInfoResponseDto>(root, ".well-known/serviceinfo", cancellationToken);
        if (info?.Software?.Name != "KoboldCpp")
        {
            return null;
        }

        var models = await ProbeJsonAsync<ModelsResponseDto>(root, OpenAiPath + "models", cancellationToken);
        return new AiServerProbeDto { ServerType = ServerType, DisplayName = DisplayName, BaseUrl = root.BaseUrl, Version = info.Software.Version, ModelCount = models?.Data.Count };
    }

    public override async Task<AiServerInfoDto> GetInfoAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var version = await GetJsonAsync<VersionResponseDto>(connection, "api/extra/version", cancellationToken);
        var models = await GetJsonAsync<ModelsResponseDto>(connection, OpenAiPath + "models", cancellationToken);
        return new AiServerInfoDto { Version = version.Version, ModelCount = models.Data.Count };
    }

    /// <summary>Modellen med det kontekstvindue, den er indlæst med. Den kan altid samtale og kalde værktøjer. Størrelsen oplyses ikke.</summary>
    public override async Task<List<AiModelDto>> ListModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var models = await GetJsonAsync<ModelsResponseDto>(connection, OpenAiPath + "models", cancellationToken);
        var context = (await GetJsonAsync<ValueResponseDto>(connection, "api/extra/true_max_context_length", cancellationToken)).Value;
        return models.Data
            .Select(x => new AiModelDto { Name = x.Id, ContextLength = context, Capabilities = [AiModelCapabilities.Completion, AiModelCapabilities.Tools] })
            .OrderBy(x => x.Name)
            .ToList();
    }

    /// <summary>Modellen er altid indlæst. VRAM oplyses ikke.</summary>
    public override async Task<List<AiLoadedModelDto>> ListLoadedModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var models = await ListModelsAsync(connection, cancellationToken);
        return models.Select(x => new AiLoadedModelDto { Name = x.Name, ContextLength = x.ContextLength }).ToList();
    }

    /// <summary>Tænkning slås fra med skabelonens enable_thinking, når samtalen beder om det.</summary>
    protected override void PrepareChatRequest(ChatCompletionRequestDto body, AiChatRequestDto request)
    {
        if (request.Think == false)
        {
            body.ChatTemplateKwargs = new Dictionary<string, object> { ["enable_thinking"] = false };
        }
    }
}
