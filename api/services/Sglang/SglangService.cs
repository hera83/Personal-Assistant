using System.Net;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.OpenAiCompatible;
using api.Services.OpenAiCompatible.Dtos.Chat;
using api.Services.Sglang.Dtos.Models;
using api.Services.Sglang.Dtos.Server;
using api.Services.Sglang.Interfaces;

namespace api.Services.Sglang;

/// <summary>
/// SGLang (aiservers.md regel 20): samtale, værktøjer og embeddings over det OpenAI-kompatible API under /v1 (arvet), versionen og hukommelsen
/// fra /server_info og modellens evner fra /model_info. Én proces serverer én model, der altid er indlæst. Hvad serveren kan, afhænger af,
/// hvordan den er startet (aiservers.md regel 21): en embeddings-model (--is-embedding) kan ikke bruges til samtale, og uden --tool-call-parser
/// kommer værktøjskald som tekst i svaret, så værktøjer slås fra. Adressen gemmes med serverens rod, fx http://server:30000.
/// </summary>
public class SglangService(IHttpClientFactory httpClientFactory) : OpenAiCompatibleService(httpClientFactory), ISglangService
{
    private const double BytesPerGb = 1024d * 1024 * 1024;

    public override string ServerType => AiServerTypes.Sglang;

    public override string DisplayName => "SGLang";

    public override AiServerCapabilities Capabilities => AiServerCapabilities.ListModels | AiServerCapabilities.LoadedModels | AiServerCapabilities.Chat |
                                                         AiServerCapabilities.Embeddings | AiServerCapabilities.Tools | AiServerCapabilities.Version;

    protected override string OpenAiPath => "v1/";

    protected override AiServerException CreateException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null) =>
        new SglangException(statusCode, message, upstreamStatusCode);

    /// <summary>
    /// Find automatisk: modellerne har owned_by "sglang". Har serveren en nøgle, kræver alt andet end /health, /ready og /metrics den,
    /// så skriv nøglen i Find automatisk.
    /// </summary>
    public override async Task<AiServerProbeDto?> ProbeAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var root = connection with { BaseUrl = RootUrl(connection.BaseUrl) };
        var models = await ProbeJsonAsync<ModelsResponseDto>(root, OpenAiPath + "models", cancellationToken);
        if (models?.Data.Any(x => x.OwnedBy == "sglang") != true)
        {
            return null;
        }

        var info = await ProbeJsonAsync<ServerInfoResponseDto>(root, "server_info", cancellationToken);
        return new AiServerProbeDto { ServerType = ServerType, DisplayName = DisplayName, BaseUrl = root.BaseUrl, Version = info?.Version, ModelCount = models.Data.Count };
    }

    /// <summary>Versionen og det, serveren kan: samtale eller embeddings efter modellen og værktøjer kun med en tool-call-parser.</summary>
    public override async Task<AiServerInfoDto> GetInfoAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var server = await ServerInfoAsync(connection, cancellationToken);
        var model = await ModelInfoAsync(connection, cancellationToken);
        var models = await GetJsonAsync<ModelsResponseDto>(connection, OpenAiPath + "models", cancellationToken);
        var info = new AiServerInfoDto { Version = server.Version, ModelCount = models.Data.Count };
        if (!model.IsGeneration)
        {
            info.Capabilities = Capabilities & ~(AiServerCapabilities.Chat | AiServerCapabilities.Tools);
            info.Note = "Serveren kører en embeddings-model, så den kan kun bruges til embeddings.";
        }
        else if (model.ToolCallParser is null)
        {
            info.Capabilities = Capabilities & ~(AiServerCapabilities.Embeddings | AiServerCapabilities.Tools);
            info.Note = "Serveren er startet uden --tool-call-parser, så assistenten bruger ingen værktøjer med den.";
        }
        else
        {
            info.Capabilities = Capabilities & ~AiServerCapabilities.Embeddings;
        }

        return info;
    }

    /// <summary>Modellen og evt. LoRA-adaptere med kontekstvinduet og evnerne fra /model_info.</summary>
    public override async Task<List<AiModelDto>> ListModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var models = (await GetJsonAsync<ModelsResponseDto>(connection, OpenAiPath + "models", cancellationToken)).Data;
        var capabilities = ToCapabilities(await ModelInfoAsync(connection, cancellationToken));
        return models.Select(x => new AiModelDto { Name = x.Id, ContextLength = ContextLength(x, models), Capabilities = capabilities })
            .OrderBy(x => x.Name)
            .ToList();
    }

    /// <summary>
    /// Modellen er altid indlæst. VRAM er vægtene, KV-cachens pulje og CUDA-graferne, summeret over DP-ranks. SGLang reserverer puljen ved
    /// opstart (--mem-fraction-static), så forbruget afhænger ikke af kontekstvinduet.
    /// </summary>
    public override async Task<List<AiLoadedModelDto>> ListLoadedModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var models = (await GetJsonAsync<ModelsResponseDto>(connection, OpenAiPath + "models", cancellationToken)).Data;
        var server = await ServerInfoAsync(connection, cancellationToken);
        var usage = server.InternalStates.Select(x => x.MemoryUsage).OfType<MemoryUsageDto>().ToList();
        long? bytes = usage.Count == 0 ? null
            : (long)(usage.Sum(x => (x.Weight ?? 0) + (x.Kvcache ?? 0) + (x.Graph?.Values.Sum() ?? 0)) * BytesPerGb);
        return models.Where(x => x.Parent is null)
            .Select(x => new AiLoadedModelDto { Name = x.Id, ContextLength = x.MaxModelLen ?? server.ContextLength, SizeBytes = bytes, SizeVramBytes = bytes })
            .ToList();
    }

    /// <summary>Tænkning slås fra med reasoning_effort "none", som SGLang oversætter til skabelonens enable_thinking.</summary>
    protected override void PrepareChatRequest(ChatCompletionRequestDto body, AiChatRequestDto request)
    {
        if (request.Think == false)
        {
            body.ReasoningEffort = "none";
        }
    }

    /// <summary>/server_info, eller /get_server_info på SGLang før 0.5.6.</summary>
    private async Task<ServerInfoResponseDto> ServerInfoAsync(AiServerConnection connection, CancellationToken cancellationToken) =>
        await GetJsonIfFoundAsync<ServerInfoResponseDto>(connection, "server_info", cancellationToken)
        ?? await GetJsonAsync<ServerInfoResponseDto>(connection, "get_server_info", cancellationToken);

    /// <summary>/model_info, eller /get_model_info på SGLang før 0.5.6.</summary>
    private async Task<ModelInfoResponseDto> ModelInfoAsync(AiServerConnection connection, CancellationToken cancellationToken) =>
        await GetJsonIfFoundAsync<ModelInfoResponseDto>(connection, "model_info", cancellationToken)
        ?? await GetJsonAsync<ModelInfoResponseDto>(connection, "get_model_info", cancellationToken);

    private static List<string> ToCapabilities(ModelInfoResponseDto model)
    {
        if (!model.IsGeneration)
        {
            return [AiModelCapabilities.Embedding];
        }

        var capabilities = new List<string> { AiModelCapabilities.Completion };
        if (model.ToolCallParser is not null)
        {
            capabilities.Add(AiModelCapabilities.Tools);
        }

        if (model.HasImageUnderstanding == true)
        {
            capabilities.Add(AiModelCapabilities.Vision);
        }

        if (model.HasAudioUnderstanding == true)
        {
            capabilities.Add(AiModelCapabilities.Audio);
        }

        if (model.ReasoningParser is not null)
        {
            capabilities.Add(AiModelCapabilities.Thinking);
        }

        return capabilities;
    }

    private static int? ContextLength(ModelItemDto model, List<ModelItemDto> models) =>
        model.MaxModelLen ?? models.FirstOrDefault(x => x.Id == model.Parent)?.MaxModelLen;
}
