using System.Net;
using System.Text.Json;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.LlamaSwap.Dtos.Errors;
using api.Services.LlamaSwap.Dtos.Models;
using api.Services.LlamaSwap.Dtos.Server;
using api.Services.LlamaSwap.Interfaces;
using api.Services.OpenAiCompatible;
using api.Services.OpenAiCompatible.Dtos.Chat;

namespace api.Services.LlamaSwap;

/// <summary>
/// llama-swap (aiservers.md regel 20): en proxy, der starter og stopper modellernes servere (typisk llama-server) efter feltet model.
/// Samtale, værktøjer og embeddings går gennem det OpenAI-kompatible API under /v1 (arvet). Versionen kommer fra /api/version, modellerne med
/// evner og kontekstvindue fra /v1/models og de indlæste fra /running. Modeller indlæses (opvarmning) med /upstream/&lt;model&gt;/health og
/// fjernes med /api/models/unload/&lt;model&gt;. Kontekstvinduet står i llama-swap's konfiguration og kan ikke sættes pr. kald.
/// Adressen gemmes med serverens rod, fx http://server:8080.
/// </summary>
public class LlamaSwapService(IHttpClientFactory httpClientFactory) : OpenAiCompatibleService(httpClientFactory), ILlamaSwapService
{
    /// <summary>Det, der virker uden llama-swap's egne endpoints (aiservers.md regel 21).</summary>
    private const AiServerCapabilities OpenAiOnly = AiServerCapabilities.ListModels | AiServerCapabilities.Chat | AiServerCapabilities.Embeddings |
                                                    AiServerCapabilities.Tools;

    /// <summary>Indlæsningen venter, til modellens server er klar (llama-swap's healthCheckTimeout), og store modeller kan tage minutter.</summary>
    private const int LoadTimeoutSeconds = 15 * 60;

    public override string ServerType => AiServerTypes.LlamaSwap;

    public override string DisplayName => "llama-swap";

    public override AiServerCapabilities Capabilities => OpenAiOnly | AiServerCapabilities.Version | AiServerCapabilities.LoadedModels |
                                                         AiServerCapabilities.LoadModel | AiServerCapabilities.UnloadModel;

    protected override string OpenAiPath => "v1/";

    protected override AiServerException CreateException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null) =>
        new LlamaSwapException(statusCode, message, upstreamStatusCode);

    /// <summary>
    /// Find automatisk: GET /health er altid åben og svarer teksten OK. /running bekræfter det, eller llama-swap's 401 med src "llama-swap",
    /// når serveren kræver en nøgle.
    /// </summary>
    public override async Task<AiServerProbeDto?> ProbeAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var root = connection with { BaseUrl = RootUrl(connection.BaseUrl) };
        var health = await ProbeTextAsync(root, "health", cancellationToken);
        if (health?.Trim() != "OK")
        {
            return null;
        }

        var running = await ProbeGetAsync<RunningResponseDto>(root, "running", cancellationToken);
        var recognized = running?.Body is { Running: not null } ||
                         (running?.StatusCode == HttpStatusCode.Unauthorized && IsLlamaSwapError(running.Text));
        if (!recognized)
        {
            return null;
        }

        var version = await ProbeJsonAsync<VersionResponseDto>(root, "api/version", cancellationToken);
        var models = await ProbeJsonAsync<ModelListResponseDto>(root, OpenAiPath + "models", cancellationToken);
        return new AiServerProbeDto
        {
            ServerType = ServerType,
            DisplayName = DisplayName,
            BaseUrl = root.BaseUrl,
            Version = version?.Version,
            ModelCount = models?.Data.Count(IsListed)
        };
    }

    /// <summary>Uden /api/version (ældre llama-swap) bruges kun det OpenAI-kompatible API (aiservers.md regel 21).</summary>
    public override async Task<AiServerInfoDto> GetInfoAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var version = await GetJsonIfFoundAsync<VersionResponseDto>(connection, "api/version", cancellationToken);
        var models = await ListModelsAsync(connection, cancellationToken);
        if (string.IsNullOrWhiteSpace(version?.Version))
        {
            return new AiServerInfoDto
            {
                ModelCount = models.Count,
                Capabilities = OpenAiOnly,
                Note = "llama-swap oplyste ikke sin version (GET /api/version), så appen bruger kun det OpenAI-kompatible API. " +
                       "Opdatér llama-swap for at kunne se, indlæse og fjerne modeller fra appen."
            };
        }

        return new AiServerInfoDto { Version = version.Version, ModelCount = models.Count };
    }

    /// <summary>Modellerne i llama-swap's konfiguration uden aliasser, med evner og kontekstvindue, når llama-swap kender dem.</summary>
    public override async Task<List<AiModelDto>> ListModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var models = await GetJsonAsync<ModelListResponseDto>(connection, OpenAiPath + "models", cancellationToken);
        return models.Data.Where(IsListed)
            .Select(x => new AiModelDto { Name = x.Id, ContextLength = Positive(x.ContextLength), Capabilities = CapabilitiesOf(x) })
            .OrderBy(x => x.Name)
            .ToList();
    }

    /// <summary>Modellerne i /running med tilstanden ready og kontekstvinduet fra /v1/models.</summary>
    public override async Task<List<AiLoadedModelDto>> ListLoadedModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var running = await GetJsonAsync<RunningResponseDto>(connection, "running", cancellationToken);
        var ready = (running.Running ?? []).Where(x => x.State == "ready").Select(x => x.Model).Distinct().ToList();
        if (ready.Count == 0)
        {
            return [];
        }

        var models = await GetJsonAsync<ModelListResponseDto>(connection, OpenAiPath + "models", cancellationToken);
        var contexts = models.Data.GroupBy(x => x.Id).ToDictionary(x => x.Key, x => x.First().ContextLength);
        return ready.Select(x => new AiLoadedModelDto { Name = x, ContextLength = Positive(contexts.GetValueOrDefault(x)) }).ToList();
    }

    /// <summary>
    /// Opvarmning: GET /upstream/&lt;model&gt;/health starter modellens server og svarer, når den er klar. Kører en anden model i samme
    /// gruppe, stopper llama-swap den. Kontekstvinduet står i konfigurationen og kan ikke sættes her.
    /// </summary>
    public override Task LoadModelAsync(AiServerConnection connection, AiLoadModelRequestDto request, CancellationToken cancellationToken = default) =>
        SendWithoutResultAsync(connection, HttpMethod.Get, $"upstream/{Uri.EscapeDataString(request.Model)}/health", null, cancellationToken, LoadTimeoutSeconds);

    /// <summary>POST /api/models/unload/&lt;model&gt; stopper modellens server.</summary>
    public override Task UnloadModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default) =>
        SendWithoutResultAsync(connection, HttpMethod.Post, $"api/models/unload/{Uri.EscapeDataString(model)}", null, cancellationToken);

    /// <summary>Modellernes servere er typisk llama-server, som slår tænkning fra med chat-skabelonen.</summary>
    protected override void PrepareChatRequest(ChatCompletionRequestDto body, AiChatRequestDto request)
    {
        if (request.Think == false)
        {
            body.ChatTemplateKwargs = new Dictionary<string, object> { ["enable_thinking"] = false };
        }
    }

    /// <summary>Aliasser er samme model under et andet navn og vises ikke.</summary>
    private static bool IsListed(ModelRecordDto model) => model.Meta?.Llamaswap?.Type != "alias";

    /// <summary>
    /// Evnerne fra listen. Har modellen hverken evner eller arkitektur, har llama-swap ikke opdaget den endnu (den har ikke været indlæst),
    /// og evnerne sættes i hånden ved aktivering.
    /// </summary>
    private static List<string> CapabilitiesOf(ModelRecordDto model)
    {
        if (Flag(model, "embeddings"))
        {
            return [AiModelCapabilities.Embedding];
        }

        if (model.Capabilities is null && model.Architecture is null)
        {
            return [];
        }

        var inputs = model.Architecture?.InputModalities ?? [];
        var capabilities = new List<string> { AiModelCapabilities.Completion };
        if (Flag(model, "function_calling"))
        {
            capabilities.Add(AiModelCapabilities.Tools);
        }

        if (inputs.Contains("image"))
        {
            capabilities.Add(AiModelCapabilities.Vision);
        }

        if (inputs.Contains("audio"))
        {
            capabilities.Add(AiModelCapabilities.Audio);
        }

        if (model.Meta?.Llamaswap?.Reasoning == true)
        {
            capabilities.Add(AiModelCapabilities.Thinking);
        }

        return capabilities;
    }

    /// <summary>llama-swap udelader kontekstvinduet (0), når det ikke kendes.</summary>
    private static int? Positive(int? value) => value is > 0 ? value : null;

    private static bool Flag(ModelRecordDto model, string name) =>
        model.Capabilities?.TryGetValue(name, out var value) == true && value.ValueKind == JsonValueKind.True;

    /// <summary>llama-swap's egne fejl har src "llama-swap". Et svar, der ikke er JSON, er ikke llama-swap's.</summary>
    private static bool IsLlamaSwapError(string text)
    {
        try
        {
            return JsonSerializer.Deserialize<ErrorEnvelopeDto>(text, Json)?.Src == "llama-swap";
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
