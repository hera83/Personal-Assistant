using System.Net;
using System.Text.Json;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.LiteLlm.Dtos.Errors;
using api.Services.LiteLlm.Dtos.Models;
using api.Services.LiteLlm.Dtos.Server;
using api.Services.LiteLlm.Interfaces;
using api.Services.OpenAiCompatible;
using api.Services.OpenAiCompatible.Dtos.Models;

namespace api.Services.LiteLlm;

/// <summary>
/// LiteLLM-proxyen (aiservers.md regel 20): en router foran andre servere, som aldrig selv indlæser modeller. Samtale, værktøjer og
/// embeddings går gennem det OpenAI-kompatible API under /v1 (arvet). Versionen kommer fra /health/readiness/details og modellernes
/// evner og kontekstvindue fra /v1/model/info, når LiteLLM kender modellen, eller når de står i konfigurationen.
/// Adressen gemmes med serverens rod, fx http://server:4000.
/// </summary>
public class LiteLlmService(IHttpClientFactory httpClientFactory) : OpenAiCompatibleService(httpClientFactory), ILiteLlmService
{
    /// <summary>LiteLLM's svar på /health/liveliness: en JSON-tekst med anførselstegn.</summary>
    private const string AliveText = "\"I'm alive!\"";

    public override string ServerType => AiServerTypes.LiteLlm;

    public override string DisplayName => "LiteLLM";

    public override AiServerCapabilities Capabilities => AiServerCapabilities.ListModels | AiServerCapabilities.Chat | AiServerCapabilities.Embeddings |
                                                         AiServerCapabilities.Tools | AiServerCapabilities.Version;

    protected override string OpenAiPath => "v1/";

    protected override AiServerException CreateException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null) =>
        new LiteLlmException(statusCode, message, upstreamStatusCode);

    /// <summary>
    /// Find automatisk: GET /health/liveliness er åben og svarer "I'm alive!". GET /health kaldes aldrig, for på LiteLLM sender den et
    /// rigtigt kald til hver model. Versionen kommer fra det åbne /openapi.json.
    /// </summary>
    public override async Task<AiServerProbeDto?> ProbeAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var root = connection with { BaseUrl = RootUrl(connection.BaseUrl) };
        var alive = await ProbeTextAsync(root, "health/liveliness", cancellationToken);
        if (alive?.Trim() != AliveText)
        {
            return null;
        }

        var document = await ProbeJsonAsync<OpenApiDocumentDto>(root, "openapi.json", cancellationToken);
        var models = await ProbeJsonAsync<ModelsResponseDto>(root, OpenAiPath + "models", cancellationToken);
        return new AiServerProbeDto
        {
            ServerType = ServerType,
            DisplayName = DisplayName,
            BaseUrl = root.BaseUrl,
            Version = document?.Info is { Title: "LiteLLM API" } info ? info.Version : null,
            ModelCount = models?.Data.Count
        };
    }

    /// <summary>
    /// Versionen fra GET /health/readiness/details (kræver nøglen, fra v1.84). Ældre versioner har den i det åbne /health/readiness.
    /// Antal modeller fra /v1/models, så en forkert nøgle opdages.
    /// </summary>
    public override async Task<AiServerInfoDto> GetInfoAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var readiness = await GetJsonIfFoundAsync<ReadinessResponseDto>(connection, "health/readiness/details", cancellationToken)
                        ?? await GetJsonAsync<ReadinessResponseDto>(connection, "health/readiness", cancellationToken);
        var models = await GetJsonAsync<ModelsResponseDto>(connection, OpenAiPath + "models", cancellationToken);
        return new AiServerInfoDto
        {
            Version = readiness.LitellmVersion,
            ModelCount = models.Data.Count,
            Capabilities = string.IsNullOrWhiteSpace(readiness.LitellmVersion) ? Capabilities & ~AiServerCapabilities.Version : null
        };
    }

    /// <summary>
    /// Modellerne, nøglen må bruge (/v1/models), med evner og kontekstvindue fra /v1/model/info. Har en model flere deployments,
    /// bruges den første, der kender en værdi.
    /// </summary>
    public override async Task<List<AiModelDto>> ListModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var models = await GetJsonAsync<ModelsResponseDto>(connection, OpenAiPath + "models", cancellationToken);
        var info = await GetJsonAsync<ModelInfoResponseDto>(connection, OpenAiPath + "model/info", cancellationToken);
        var deployments = info.Data.Where(x => x.ModelInfo is not null).ToLookup(x => x.ModelName, x => x.ModelInfo!);
        return models.Data.Select(x => x.Id).Distinct()
            .Select(name => ToModel(name, deployments[name].ToList()))
            .OrderBy(x => x.Name)
            .ToList();
    }

    /// <summary>En forkert nøgle på en LiteLLM uden database giver 400 no_db_connection og ikke 401 (kun master-nøglen virker).</summary>
    protected override bool IsKeyRejected(HttpStatusCode statusCode, string body) =>
        base.IsKeyRejected(statusCode, body) || (statusCode == HttpStatusCode.BadRequest && ErrorType(body) == "no_db_connection");

    private static AiModelDto ToModel(string name, List<DeploymentModelInfoDto> deployments)
    {
        var context = deployments.Select(x => x.MaxInputTokens).FirstOrDefault(x => x is >= 1 and <= int.MaxValue);
        return new AiModelDto
        {
            Name = name,
            ContextLength = context is { } tokens ? (int)tokens : null,
            Capabilities = CapabilitiesOf(deployments)
        };
    }

    /// <summary>
    /// Evnerne ud fra mode og supports_*-felterne. Kender LiteLLM hverken mode eller evner (egne modeller uden model_info), er listen tom,
    /// og evnerne sættes i hånden ved aktivering.
    /// </summary>
    private static List<string> CapabilitiesOf(List<DeploymentModelInfoDto> deployments)
    {
        var mode = deployments.Select(x => x.Mode).FirstOrDefault(x => !string.IsNullOrEmpty(x));
        if (mode == "embedding")
        {
            return [AiModelCapabilities.Embedding];
        }

        bool Supports(Func<DeploymentModelInfoDto, bool?> flag) => deployments.Any(x => flag(x) == true);
        var tools = Supports(x => x.SupportsFunctionCalling);
        var vision = Supports(x => x.SupportsVision);
        var audio = Supports(x => x.SupportsAudioInput);
        var thinking = Supports(x => x.SupportsReasoning);
        if (mode is not ("chat" or "completion" or "responses") && !(mode is null && (tools || vision || audio || thinking)))
        {
            return [];
        }

        var capabilities = new List<string> { AiModelCapabilities.Completion };
        if (tools)
        {
            capabilities.Add(AiModelCapabilities.Tools);
        }

        if (vision)
        {
            capabilities.Add(AiModelCapabilities.Vision);
        }

        if (audio)
        {
            capabilities.Add(AiModelCapabilities.Audio);
        }

        if (thinking)
        {
            capabilities.Add(AiModelCapabilities.Thinking);
        }

        return capabilities;
    }

    /// <summary>error.type fra LiteLLM's fejl, eller null, når svaret ikke har det format.</summary>
    private static string? ErrorType(string body)
    {
        try
        {
            return JsonSerializer.Deserialize<ErrorEnvelopeDto>(body, Json)?.Error?.Type;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
