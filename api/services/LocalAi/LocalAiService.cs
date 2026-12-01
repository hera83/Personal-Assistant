using System.Globalization;
using System.Net;
using System.Runtime.CompilerServices;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.LocalAi.Dtos.Backend;
using api.Services.LocalAi.Dtos.Gallery;
using api.Services.LocalAi.Dtos.Models;
using api.Services.LocalAi.Dtos.Server;
using api.Services.LocalAi.Interfaces;
using api.Services.OpenAiCompatible;

namespace api.Services.LocalAi;

/// <summary>
/// LocalAI (aiservers.md regel 20): samtale, værktøjer og embeddings over det OpenAI-kompatible API under /v1 (arvet), versionen fra
/// /.well-known/localai.json, modellerne med evner og kontekstvindue fra /v1/models/capabilities, de indlæste fra /system, indlæsning og
/// fjernelse med /backend/load og /backend/shutdown og download og sletning som jobs i galleriet. Kontekstvinduet står i modellens
/// konfiguration og kan ikke sendes med. Adressen gemmes med serverens rod, fx http://server:8080.
/// </summary>
public class LocalAiService(IHttpClientFactory httpClientFactory) : OpenAiCompatibleService(httpClientFactory), ILocalAiService
{
    private const AiServerCapabilities OpenAiOnly = AiServerCapabilities.ListModels | AiServerCapabilities.Chat | AiServerCapabilities.Embeddings | AiServerCapabilities.Tools;

    /// <summary>/backend/load kom i LocalAI 4.6.0.</summary>
    private static readonly Version LoadEndpointVersion = new(4, 6, 0);

    public override string ServerType => AiServerTypes.LocalAi;

    public override string DisplayName => "LocalAI";

    public override AiServerCapabilities Capabilities => OpenAiOnly | AiServerCapabilities.LoadedModels | AiServerCapabilities.Version |
                                                         AiServerCapabilities.LoadModel | AiServerCapabilities.UnloadModel |
                                                         AiServerCapabilities.PullModel | AiServerCapabilities.DeleteModel;

    /// <summary>Hvor ofte et job i galleriet læses. Testene sætter den kortere.</summary>
    public TimeSpan PollInterval { get; init; } = TimeSpan.FromSeconds(1);

    protected override string OpenAiPath => "v1/";

    protected override AiServerException CreateException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null) =>
        new LocalAiException(statusCode, message, upstreamStatusCode);

    /// <summary>Find automatisk: /.well-known/localai.json er åben og har versionen og chat-endpointet (LocalAI 4.2 og nyere).</summary>
    public override async Task<AiServerProbeDto?> ProbeAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var root = connection with { BaseUrl = RootUrl(connection.BaseUrl) };
        var discovery = await ProbeJsonAsync<DiscoveryResponseDto>(root, ".well-known/localai.json", cancellationToken);
        if (discovery?.Version is null || discovery.Endpoints?.GetValueOrDefault("chat_completions") != "/v1/chat/completions")
        {
            return null;
        }

        var models = await ProbeJsonAsync<CapabilitiesResponseDto>(root, OpenAiPath + "models/capabilities", cancellationToken);
        return new AiServerProbeDto { ServerType = ServerType, DisplayName = DisplayName, BaseUrl = root.BaseUrl, Version = ShortVersion(discovery.Version), ModelCount = models?.Data.Count };
    }

    /// <summary>Versionen fra /.well-known/localai.json (før 4.2: /version). Indlæsning kræver 4.6, og en ukendt version giver kun det OpenAI-kompatible API.</summary>
    public override async Task<AiServerInfoDto> GetInfoAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var discovery = await GetJsonIfFoundAsync<DiscoveryResponseDto>(connection, ".well-known/localai.json", cancellationToken)
                        ?? await GetJsonAsync<DiscoveryResponseDto>(connection, "version", cancellationToken);
        var version = ShortVersion(discovery.Version);
        var models = await GetJsonAsync<CapabilitiesResponseDto>(connection, OpenAiPath + "models/capabilities", cancellationToken);
        var info = new AiServerInfoDto { Version = version, ModelCount = models.Data.Count };
        if (ParseVersion(version) is not { } parsed)
        {
            info.Capabilities = OpenAiOnly;
            info.Note = $"Versionen {version ?? "(ukendt)"} kendes ikke, så kun det OpenAI-kompatible API bruges.";
        }
        else if (parsed < LoadEndpointVersion)
        {
            info.Capabilities = Capabilities & ~AiServerCapabilities.LoadModel;
            info.Note = "Modeller indlæses først ved første kald. Opdatér til LocalAI 4.6 eller nyere for at indlæse dem på forhånd.";
        }

        return info;
    }

    /// <summary>Modellerne med evner (chat, embeddings, tools, thinking og billeder eller lyd ind) og kontekstvinduet fra konfigurationen.</summary>
    public override async Task<List<AiModelDto>> ListModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var models = await GetJsonAsync<CapabilitiesResponseDto>(connection, OpenAiPath + "models/capabilities", cancellationToken);
        return models.Data.Select(x => new AiModelDto { Name = x.Id, ContextLength = x.ContextSize, Capabilities = ToCapabilities(x) })
            .OrderBy(x => x.Name)
            .ToList();
    }

    /// <summary>De indlæste modeller fra /system. VRAM kun med Linux DRM (ikke med NVIDIA's egen driver).</summary>
    public override async Task<List<AiLoadedModelDto>> ListLoadedModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var system = await GetJsonAsync<SystemResponseDto>(connection, "system", cancellationToken);
        var contexts = (await GetJsonAsync<CapabilitiesResponseDto>(connection, OpenAiPath + "models/capabilities", cancellationToken)).Data
            .ToDictionary(x => x.Id, x => x.ContextSize);
        return system.LoadedModels
            .Select(x => new AiLoadedModelDto { Name = x.Id, ContextLength = contexts.GetValueOrDefault(x.Id), SizeBytes = x.SizeVram, SizeVramBytes = x.SizeVram })
            .ToList();
    }

    /// <summary>POST /backend/load: venter, til modellen er indlæst. Kontekstvinduet kommer fra modellens konfiguration.</summary>
    public override Task LoadModelAsync(AiServerConnection connection, AiLoadModelRequestDto request, CancellationToken cancellationToken = default) =>
        SendWithoutResultAsync(connection, HttpMethod.Post, "backend/load", new ModelNameRequestDto { Model = request.Model }, cancellationToken);

    /// <summary>POST /backend/shutdown. En model, der ikke er indlæst, giver 404 og er allerede fjernet.</summary>
    public override async Task UnloadModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default)
    {
        using var client = CreateClient(connection);
        using var message = new HttpRequestMessage(HttpMethod.Post, "backend/shutdown") { Content = JsonContent(new ModelNameRequestDto { Model = model }) };
        using var response = await SendAsync(client, message, cancellationToken);
        if (response.StatusCode != HttpStatusCode.NotFound)
        {
            await EnsureSuccessAsync(response, cancellationToken);
        }
    }

    /// <summary>
    /// Henter en model fra galleriet (fx "localai@bert-embeddings") med /models/apply eller fra en adresse (fx "huggingface://owner/repo")
    /// med /models/import-uri og melder fremdriften fra jobbet.
    /// </summary>
    public override async IAsyncEnumerable<AiModelProgressDto> PullModelAsync(AiServerConnection connection, string model,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var job = model.Contains("://", StringComparison.Ordinal)
            ? await PostJsonAsync<JobStartedResponseDto>(connection, "models/import-uri", new ImportUriRequestDto { Uri = model }, cancellationToken)
            : await PostJsonAsync<JobStartedResponseDto>(connection, "models/apply", new ApplyModelRequestDto { Id = model }, cancellationToken);
        await foreach (var status in FollowJobAsync(connection, job.Uuid, model, cancellationToken))
        {
            yield return status.Processed
                ? new AiModelProgressDto { Status = "success", CompletedBytes = status.TotalBytes, TotalBytes = status.TotalBytes, Done = true }
                : new AiModelProgressDto { Status = "downloading", CompletedBytes = status.CurrentBytes, TotalBytes = status.TotalBytes };
        }
    }

    /// <summary>POST /models/delete/{name}: fjerner modellen fra VRAM og sletter konfiguration og filer. Venter, til jobbet er færdigt.</summary>
    public override async Task DeleteModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default)
    {
        var job = await PostJsonAsync<JobStartedResponseDto>(connection, "models/delete/" + Uri.EscapeDataString(model), null, cancellationToken);
        await foreach (var _ in FollowJobAsync(connection, job.Uuid, model, cancellationToken))
        {
        }
    }

    /// <summary>Læser jobbet, til det er færdigt (processed). En fejl i jobbet bliver til 502 med LocalAI's besked.</summary>
    private async IAsyncEnumerable<JobStatusResponseDto> FollowJobAsync(AiServerConnection connection, string uuid, string model,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        while (true)
        {
            var status = await GetJsonAsync<JobStatusResponseDto>(connection, "models/jobs/" + Uri.EscapeDataString(uuid), cancellationToken);
            if (!string.IsNullOrEmpty(status.Error))
            {
                throw CreateException(HttpStatusCode.BadGateway, $"LocalAI kunne ikke behandle {model}: {status.Error}");
            }

            yield return status;
            if (status.Processed)
            {
                yield break;
            }

            await Task.Delay(PollInterval, cancellationToken);
        }
    }

    private static List<string> ToCapabilities(ModelCapabilitiesDto model)
    {
        var capabilities = new List<string>();
        if (model.Capabilities.Contains("chat"))
        {
            capabilities.Add(AiModelCapabilities.Completion);
        }

        if (model.Capabilities.Contains("tools"))
        {
            capabilities.Add(AiModelCapabilities.Tools);
        }

        if (model.InputModalities.Contains("image"))
        {
            capabilities.Add(AiModelCapabilities.Vision);
        }

        if (model.InputModalities.Contains("audio"))
        {
            capabilities.Add(AiModelCapabilities.Audio);
        }

        if (model.Capabilities.Contains("thinking"))
        {
            capabilities.Add(AiModelCapabilities.Thinking);
        }

        if (model.Capabilities.Contains("embeddings"))
        {
            capabilities.Add(AiModelCapabilities.Embedding);
        }

        return capabilities;
    }

    /// <summary>"v5.0.1 (a1b2c3d4)" bliver til "v5.0.1".</summary>
    private static string? ShortVersion(string? version) =>
        version is null ? null : version.Split(" (", 2)[0].Trim();

    private static Version? ParseVersion(string? version)
    {
        var text = version?.TrimStart('v', 'V');
        return text is not null && Version.TryParse(string.Join('.', text.Split('.', '-').Take(3)), out var parsed) ? parsed : null;
    }
}
