using System.Globalization;
using System.Net;
using System.Text.Json;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.OpenAiCompatible;
using api.Services.OpenAiCompatible.Dtos.Chat;
using api.Services.Xinference.Dtos.Models;
using api.Services.Xinference.Dtos.Server;
using api.Services.Xinference.Interfaces;

namespace api.Services.Xinference;

/// <summary>
/// Xinference (aiservers.md regel 20): samtale, værktøjer og embeddings over det OpenAI-kompatible API under /v1 (arvet). Modellerne er dem,
/// der kører i Xinference, med evner, størrelse og VRAM fra /v1/models og det kontekstvindue, de er startet med, fra /v1/models/{uid}/runtime.
/// Modeller startes og stoppes i Xinference's egen brugerflade: det kræver et login som administrator, og en API-nøgle (xf-…) må kun liste,
/// samtale og lave embeddings. Adressen gemmes med serverens rod, fx http://server:9997.
/// </summary>
public class XinferenceService(IHttpClientFactory httpClientFactory) : OpenAiCompatibleService(httpClientFactory), IXinferenceService
{
    public override string ServerType => AiServerTypes.Xinference;

    public override string DisplayName => "Xinference";

    public override AiServerCapabilities Capabilities => AiServerCapabilities.ListModels | AiServerCapabilities.LoadedModels | AiServerCapabilities.Chat |
                                                         AiServerCapabilities.Embeddings | AiServerCapabilities.Tools | AiServerCapabilities.Version;

    protected override string OpenAiPath => "v1/";

    protected override AiServerException CreateException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null) =>
        new XinferenceException(statusCode, message, upstreamStatusCode);

    /// <summary>
    /// Find automatisk: de åbne GET /v1/cluster/auth ({"auth": bool}) og GET /status (uptime og workers). Modellerne tælles kun, når
    /// Xinference er åben, eller når der er en nøgle, for en forkert nøgle tæller med i Xinference's spærring af IP-adresser.
    /// </summary>
    public override async Task<AiServerProbeDto?> ProbeAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var root = connection with { BaseUrl = RootUrl(connection.BaseUrl) };
        var auth = await ProbeJsonAsync<ClusterAuthResponseDto>(root, OpenAiPath + "cluster/auth", cancellationToken);
        if (auth?.Auth is not { } required)
        {
            return null;
        }

        var status = await ProbeJsonAsync<StatusResponseDto>(root, "status", cancellationToken);
        if (status is not { Uptime: not null, Workers: not null })
        {
            return null;
        }

        var version = required ? null : await ProbeJsonAsync<VersionResponseDto>(root, OpenAiPath + "cluster/version", cancellationToken);
        var models = !required || !string.IsNullOrWhiteSpace(root.ApiKey)
            ? await ProbeJsonAsync<ModelListResponseDto>(root, OpenAiPath + "models", cancellationToken)
            : null;
        return new AiServerProbeDto
        {
            ServerType = ServerType,
            DisplayName = DisplayName,
            BaseUrl = root.BaseUrl,
            Version = version?.Version,
            ModelCount = models?.Data.Count(IsUsable)
        };
    }

    /// <summary>Versionen kan kun ses, når Xinference er åben (auth false). Med login vises den kun for administratorer, ikke for en API-nøgle.</summary>
    public override async Task<AiServerInfoDto> GetInfoAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var auth = await GetJsonAsync<ClusterAuthResponseDto>(connection, OpenAiPath + "cluster/auth", cancellationToken);
        var models = await GetJsonAsync<ModelListResponseDto>(connection, OpenAiPath + "models", cancellationToken);
        var version = auth.Auth == false
            ? (await GetJsonAsync<VersionResponseDto>(connection, OpenAiPath + "cluster/version", cancellationToken)).Version
            : null;
        return new AiServerInfoDto
        {
            Version = version,
            ModelCount = models.Data.Count(IsUsable),
            Capabilities = version is null ? Capabilities & ~AiServerCapabilities.Version : null,
            Note = version is null ? "Xinference viser kun sin version for en administrator, der er logget ind, så appen kan ikke se den med en API-nøgle." : null
        };
    }

    /// <summary>Sprogmodeller og embedding-modeller, der kører. Andre typer (rerank, billeder og lyd) kan appen ikke bruge.</summary>
    public override async Task<List<AiModelDto>> ListModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var models = await GetJsonAsync<ModelListResponseDto>(connection, OpenAiPath + "models", cancellationToken);
        var result = new List<AiModelDto>();
        foreach (var model in models.Data.Where(IsUsable))
        {
            result.Add(new AiModelDto
            {
                Name = model.Id,
                ParameterSize = ParameterSize(model.ModelSizeInBillions),
                Quantization = model.Quantization is null or "none" ? null : model.Quantization,
                Family = model.ModelFamily,
                ContextLength = await ContextLengthAsync(connection, model, cancellationToken),
                Capabilities = CapabilitiesOf(model)
            });
        }

        return result.OrderBy(x => x.Name).ToList();
    }

    /// <summary>Alle modeller, der kører, er indlæst (Xinference har ingen doven indlæsning), med VRAM fra Xinference's måling.</summary>
    public override async Task<List<AiLoadedModelDto>> ListLoadedModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var models = await GetJsonAsync<ModelListResponseDto>(connection, OpenAiPath + "models", cancellationToken);
        var result = new List<AiLoadedModelDto>();
        foreach (var model in models.Data.Where(IsUsable))
        {
            result.Add(new AiLoadedModelDto
            {
                Name = model.Id,
                SizeVramBytes = VramBytes(model.GpuMemory),
                ContextLength = await ContextLengthAsync(connection, model, cancellationToken)
            });
        }

        return result;
    }

    /// <summary>Tænkning slås fra med enable_thinking, som Xinference giver videre til chat-skabelonen for modeller, der kan begge dele.</summary>
    protected override void PrepareChatRequest(ChatCompletionRequestDto body, AiChatRequestDto request)
    {
        if (request.Think == false)
        {
            body.EnableThinking = false;
        }
    }

    private static bool IsUsable(RunningModelDto model) => model.ModelType is null or "LLM" or "embedding";

    /// <summary>Det kontekstvindue, modellen er startet med (v4.2.0), ellers modelfamiliens. Ældre versioner har ikke /runtime (404).</summary>
    private async Task<int?> ContextLengthAsync(AiServerConnection connection, RunningModelDto model, CancellationToken cancellationToken)
    {
        if (model.ModelType == "embedding")
        {
            return model.ContextLength is > 0 ? model.ContextLength : null;
        }

        var runtime = await GetJsonIfFoundAsync<RuntimeResponseDto>(connection, $"{OpenAiPath}models/{Uri.EscapeDataString(model.Id)}/runtime", cancellationToken);
        var context = runtime?.RuntimeContextLength ?? model.ContextLength;
        return context is > 0 ? context : null;
    }

    private static List<string> CapabilitiesOf(RunningModelDto model)
    {
        var abilities = model.ModelAbility;
        if (model.ModelType == "embedding" || abilities.Contains("embed"))
        {
            return [AiModelCapabilities.Embedding];
        }

        var capabilities = new List<string>();
        if (abilities.Contains("chat"))
        {
            capabilities.Add(AiModelCapabilities.Completion);
        }

        if (abilities.Contains("tools"))
        {
            capabilities.Add(AiModelCapabilities.Tools);
        }

        if (abilities.Contains("vision"))
        {
            capabilities.Add(AiModelCapabilities.Vision);
        }

        if (abilities.Contains("audio"))
        {
            capabilities.Add(AiModelCapabilities.Audio);
        }

        if (abilities.Contains("reasoning") || abilities.Contains("hybrid"))
        {
            capabilities.Add(AiModelCapabilities.Thinking);
        }

        return capabilities;
    }

    /// <summary>"0_5" bliver "0.5B", og 7 bliver "7B".</summary>
    private static string? ParameterSize(JsonElement? size) => size switch
    {
        { ValueKind: JsonValueKind.Number } number => number.GetDecimal().ToString(CultureInfo.InvariantCulture) + "B",
        { ValueKind: JsonValueKind.String } text when !string.IsNullOrWhiteSpace(text.GetString()) => text.GetString()!.Replace('_', '.') + "B",
        _ => null
    };

    /// <summary>Summen af bytes pr. worker og GPU, eller null, når der ingen frisk måling er.</summary>
    private static long? VramBytes(Dictionary<string, JsonElement>? gpuMemory)
    {
        var bytes = (gpuMemory ?? []).Values
            .Where(x => x.ValueKind == JsonValueKind.Object)
            .SelectMany(x => x.EnumerateObject())
            .Where(x => x.Value.ValueKind == JsonValueKind.Number && x.Value.TryGetInt64(out _))
            .Sum(x => x.Value.GetInt64());
        return bytes > 0 ? bytes : null;
    }
}
