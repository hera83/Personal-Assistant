using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.LlamaCpp.Dtos.Models;
using api.Services.LlamaCpp.Dtos.Server;
using api.Services.LlamaCpp.Interfaces;
using api.Services.OpenAiCompatible;
using api.Services.OpenAiCompatible.Dtos.Chat;

namespace api.Services.LlamaCpp;

/// <summary>
/// llama.cpp's llama-server (aiservers.md regel 20): samtale, værktøjer og embeddings over det OpenAI-kompatible API under /v1,
/// versionen og tilstanden fra /props og modellerne med kontekst, størrelse og kvantisering fra /v1/models.
/// I routertilstand (--models-dir eller --models-preset) kan modeller også indlæses, fjernes, hentes og slettes (se LlamaCppService.Models.cs).
/// Med én model er modellen og kontekstvinduet faste fra opstarten, og GetInfoAsync melder det (aiservers.md regel 21).
/// Adressen gemmes med serverens rod, fx http://server:9931 (8080 før build b11521).
/// </summary>
public partial class LlamaCppService(IHttpClientFactory httpClientFactory) : OpenAiCompatibleService(httpClientFactory), ILlamaCppService
{
    /// <summary>Det, der virker på alle versioner: det OpenAI-kompatible API og versionen.</summary>
    private const AiServerCapabilities OpenAiOnly = AiServerCapabilities.ListModels | AiServerCapabilities.Chat | AiServerCapabilities.Embeddings |
                                                    AiServerCapabilities.Tools | AiServerCapabilities.Version;

    /// <summary>Med én model: modellen ses som indlæst med sit kontekstvindue.</summary>
    private const AiServerCapabilities SingleModel = OpenAiOnly | AiServerCapabilities.LoadedModels;

    /// <summary>--jinja (værktøjer) blev standard i build b7180. Ældre builds afviser værktøjer uden --jinja med 500.</summary>
    private const int JinjaDefaultBuild = 7180;

    public override string ServerType => AiServerTypes.LlamaCpp;

    public override string DisplayName => "llama.cpp";

    /// <summary>Alt, typen kan i routertilstand. GetInfoAsync begrænser det til det, den enkelte server kan.</summary>
    public override AiServerCapabilities Capabilities => SingleModel | AiServerCapabilities.LoadModel | AiServerCapabilities.UnloadModel |
                                                         AiServerCapabilities.PullModel | AiServerCapabilities.DeleteModel;

    protected override string OpenAiPath => "v1/";

    protected override AiServerException CreateException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null) =>
        new LlamaCppException(statusCode, message, upstreamStatusCode);

    /// <summary>
    /// Find automatisk: GET /health er åben og har headeren Server: llama.cpp på alle svar. /props og /v1/models kræver nøglen,
    /// hvis serveren har en, så uden nøgle foreslås typen uden version og antal modeller.
    /// </summary>
    public override async Task<AiServerProbeDto?> ProbeAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var root = connection with { BaseUrl = RootUrl(connection.BaseUrl) };
        var health = await ProbeGetAsync<HealthResponseDto>(root, "health", cancellationToken);
        if (health is null || !health.Server.Contains("llama.cpp", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var props = await ProbeJsonAsync<PropsResponseDto>(root, "props", cancellationToken);
        var models = await ProbeJsonAsync<ModelsResponseDto>(root, OpenAiPath + "models", cancellationToken);
        return new AiServerProbeDto
        {
            ServerType = ServerType,
            DisplayName = DisplayName,
            BaseUrl = root.BaseUrl,
            Version = props?.BuildInfo,
            ModelCount = models?.Data.Count
        };
    }

    /// <summary>Versionen er build-nummeret (fx b12723-2d8a325). Tilstanden og build'et afgør, hvad serveren kan (aiservers.md regel 21).</summary>
    public override async Task<AiServerInfoDto> GetInfoAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var props = await GetJsonAsync<PropsResponseDto>(connection, "props", cancellationToken);
        var models = await GetJsonAsync<ModelsResponseDto>(connection, OpenAiPath + "models", cancellationToken);
        var info = new AiServerInfoDto { Version = props.BuildInfo, ModelCount = models.Data.Count };
        var build = BuildNumber(props.BuildInfo);
        if (build is null)
        {
            info.Capabilities = OpenAiOnly & ~AiServerCapabilities.Version;
            info.Note = $"Versionen {props.BuildInfo ?? "(uden build_info)"} kendes ikke, så kun det OpenAI-kompatible API bruges.";
            return info;
        }

        if (props.Role == "router")
        {
            // Download og sletning kom med feltet can_remove på modellerne. En tom liste kan ikke afgøre det, så den tillader det.
            var canManage = models.Data.Count == 0 || models.Data.Any(x => x.CanRemove is not null);
            info.Capabilities = canManage ? Capabilities : Capabilities & ~(AiServerCapabilities.PullModel | AiServerCapabilities.DeleteModel);
            info.Note = canManage ? null : "Serverens build kan ikke hente eller slette modeller. Opdatér llama.cpp for at gøre det fra appen.";
            return info;
        }

        info.Capabilities = build < JinjaDefaultBuild ? SingleModel & ~AiServerCapabilities.Tools : SingleModel;
        info.Note = "Serveren kører med én model, som vælges ved opstarten. Start llama-server i routertilstand (--models-dir eller --models-preset) " +
                    "for at indlæse, fjerne og hente modeller fra appen." +
                    (build < JinjaDefaultBuild ? " Værktøjer kræver et nyere build eller --jinja." : string.Empty);
        return info;
    }

    /// <summary>Tænkning slås fra med skabelonens enable_thinking (fx Qwen3), når samtalen beder om det.</summary>
    protected override void PrepareChatRequest(ChatCompletionRequestDto body, AiChatRequestDto request)
    {
        if (request.Think == false)
        {
            body.ChatTemplateKwargs = new Dictionary<string, object> { ["enable_thinking"] = false };
        }
    }

    /// <summary>Build-nummeret fra "b12723-2d8a325", eller null, når teksten ikke har det format.</summary>
    private static int? BuildNumber(string? buildInfo)
    {
        var match = buildInfo is null ? null : Regex.Match(buildInfo, @"^b(\d+)(-|$)");
        return match is { Success: true } && int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;
    }
}
