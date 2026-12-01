using System.Net;
using System.Runtime.CompilerServices;
using System.Text.Json;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.OpenAiCompatible;
using api.Services.TabbyApi.Dtos.Download;
using api.Services.TabbyApi.Dtos.Load;
using api.Services.TabbyApi.Dtos.Models;
using api.Services.TabbyApi.Dtos.Server;
using api.Services.TabbyApi.Interfaces;

namespace api.Services.TabbyApi;

/// <summary>
/// TabbyAPI (ExLlamaV3, aiservers.md regel 20): samtale, værktøjer og embeddings over det OpenAI-kompatible API under /v1 (arvet), modellerne
/// fra model_dir, indlæsning med kontekstvindue, fjernelse og download fra Hugging Face. TabbyAPI har én model indlæst ad gangen, og
/// kontekstvinduet sættes ved indlæsningen. Derfor sørger adapteren før hver samtale for, at rollens model er indlæst med rollens kontekstvindue.
/// Modeladministration kræver admin-nøglen (Bearer). Med en API-nøgle melder GetInfoAsync det (aiservers.md regel 21).
/// Adressen gemmes med serverens rod, fx http://server:5000.
/// </summary>
public class TabbyApiService(IHttpClientFactory httpClientFactory) : OpenAiCompatibleService(httpClientFactory), ITabbyApiService
{
    private const AiServerCapabilities AdminOnly = AiServerCapabilities.LoadModel | AiServerCapabilities.UnloadModel | AiServerCapabilities.PullModel |
                                                   AiServerCapabilities.ContextInfo;

    /// <summary>En download blokerer, til den er færdig, og har ingen fremdrift. Afbrydes kaldet, annullerer TabbyAPI den og sletter filerne.</summary>
    private const int DownloadTimeoutSeconds = 6 * 60 * 60;

    public override string ServerType => AiServerTypes.TabbyApi;

    public override string DisplayName => "TabbyAPI";

    public override AiServerCapabilities Capabilities => AiServerCapabilities.ListModels | AiServerCapabilities.LoadedModels | AiServerCapabilities.Chat |
                                                         AiServerCapabilities.Embeddings | AiServerCapabilities.Tools | AiServerCapabilities.Version | AdminOnly;

    protected override string OpenAiPath => "v1/";

    protected override AiServerException CreateException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null) =>
        new TabbyApiException(statusCode, message, upstreamStatusCode);

    /// <summary>Find automatisk: GET /.well-known/serviceinfo (altid åben) med software.name "TabbyAPI".</summary>
    public override async Task<AiServerProbeDto?> ProbeAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var root = connection with { BaseUrl = RootUrl(connection.BaseUrl) };
        var info = await ProbeJsonAsync<ServiceInfoResponseDto>(root, ".well-known/serviceinfo", cancellationToken);
        if (info?.Software?.Name != "TabbyAPI")
        {
            return null;
        }

        var status = await ProbeJsonAsync<StatusResponseDto>(root, OpenAiPath + "status", cancellationToken);
        var models = await ProbeJsonAsync<ModelsResponseDto>(root, OpenAiPath + "models", cancellationToken);
        return new AiServerProbeDto { ServerType = ServerType, DisplayName = DisplayName, BaseUrl = root.BaseUrl, Version = BackendVersion(status), ModelCount = models?.Data.Count };
    }

    /// <summary>Versionen er backendens (fx "exllamav3 1.6.7"). Med en API-nøgle kan modeller ikke indlæses, fjernes eller hentes.</summary>
    public override async Task<AiServerInfoDto> GetInfoAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var status = await GetJsonAsync<StatusResponseDto>(connection, OpenAiPath + "status", cancellationToken);
        var permission = await GetJsonAsync<PermissionResponseDto>(connection, OpenAiPath + "auth/permission", cancellationToken);
        var models = await GetJsonAsync<ModelsResponseDto>(connection, OpenAiPath + "models", cancellationToken);
        var info = new AiServerInfoDto { Version = BackendVersion(status), ModelCount = models.Data.Count };
        if (permission.Permission != "admin")
        {
            info.Capabilities = Capabilities & ~AdminOnly;
            info.Note = "Nøglen på serveren er en API-nøgle. Skriv admin-nøglen i feltet API-nøgle for at se alle modeller og indlæse, fjerne og hente dem.";
        }

        return info;
    }

    /// <summary>Modellerne med det indlæste kontekstvindue (eller modellens maksimum) og størrelsen på den indlæste. Evnerne oplyses ikke.</summary>
    public override async Task<List<AiModelDto>> ListModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var models = await GetJsonAsync<ModelsResponseDto>(connection, OpenAiPath + "models", cancellationToken);
        return models.Data.Select(x => new AiModelDto
            {
                Name = x.Id,
                ContextLength = x.MaxModelLen ?? x.Meta?.NCtxTrain,
                SizeBytes = x.Meta?.Size is > 0 ? x.Meta.Size : null
            })
            .OrderBy(x => x.Name)
            .ToList();
    }

    /// <summary>Den indlæste model med sit kontekstvindue. VRAM oplyses ikke (cachen reserveres ved indlæsningen).</summary>
    public override async Task<List<AiLoadedModelDto>> ListLoadedModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var models = await GetJsonAsync<ModelsResponseDto>(connection, OpenAiPath + "models", cancellationToken);
        return models.Data.Where(x => x.MaxModelLen is not null).Select(x => new AiLoadedModelDto { Name = x.Id, ContextLength = x.MaxModelLen }).ToList();
    }

    /// <summary>Indlæser modellen med kontekstvinduet. En anden model, eller samme model med et andet kontekstvindue, fjernes først.</summary>
    public override Task LoadModelAsync(AiServerConnection connection, AiLoadModelRequestDto request, CancellationToken cancellationToken = default) =>
        EnsureLoadedAsync(connection, request.Model, request.ContextLength, cancellationToken);

    /// <summary>POST /v1/model/unload. Uden indlæst model svarer TabbyAPI 503, og så er der intet at fjerne.</summary>
    public override async Task UnloadModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default)
    {
        var loaded = (await ListLoadedModelsAsync(connection, cancellationToken)).Any(x => x.Name == model);
        if (loaded)
        {
            await UnloadCurrentAsync(connection, cancellationToken);
        }
    }

    /// <summary>
    /// POST /v1/download fra Hugging Face: "owner/repo" eller "owner/repo:branch" (fx "turboderp/Qwen2.5-VL-7B-Instruct-exl3:4.0bpw").
    /// Kaldet blokerer, til downloaden er færdig, og TabbyAPI melder ingen fremdrift.
    /// </summary>
    public override async IAsyncEnumerable<AiModelProgressDto> PullModelAsync(AiServerConnection connection, string model,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var separator = model.LastIndexOf(':');
        var request = separator > 0
            ? new DownloadRequestDto { RepoId = model[..separator], Revision = model[(separator + 1)..] }
            : new DownloadRequestDto { RepoId = model };
        yield return new AiModelProgressDto { Status = "downloading" };
        await PostJsonAsync<DownloadResponseDto>(connection, OpenAiPath + "download", request, cancellationToken, DownloadTimeoutSeconds);
        yield return new AiModelProgressDto { Status = "success", Done = true };
    }

    /// <summary>Rollens model indlæses med rollens kontekstvindue, før samtalen sendes.</summary>
    public override async IAsyncEnumerable<AiChatChunkDto> ChatStreamAsync(AiServerConnection connection, AiChatRequestDto request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await EnsureLoadedAsync(connection, request.Model, request.ContextLength, cancellationToken);
        await foreach (var chunk in base.ChatStreamAsync(connection, request, cancellationToken))
        {
            yield return chunk;
        }
    }

    /// <summary>
    /// Sørger for, at modellen er indlæst (med kontekstvinduet, når det er sat). Strømmen fra /v1/model/load slutter uden [DONE],
    /// når modellen er indlæst, og en fejl kommer som et event med status 200.
    /// </summary>
    private async Task EnsureLoadedAsync(AiServerConnection connection, string model, int? contextLength, CancellationToken cancellationToken)
    {
        var loaded = await ListLoadedModelsAsync(connection, cancellationToken);
        if (loaded.Any(x => x.Name == model && (contextLength is null || x.ContextLength == contextLength)))
        {
            return;
        }

        if (loaded.Count > 0)
        {
            await UnloadCurrentAsync(connection, cancellationToken);
        }

        using var client = CreateClient(connection);
        using var message = new HttpRequestMessage(HttpMethod.Post, OpenAiPath + "model/load")
        {
            Content = JsonContent(new LoadModelRequestDto { ModelName = model, MaxSeqLen = contextLength })
        };
        using var response = await SendAsync(client, message, cancellationToken, HttpCompletionOption.ResponseHeadersRead);
        await EnsureSuccessAsync(response, cancellationToken);
        await foreach (var progress in ReadEventsAsync<LoadProgressDto>(response, cancellationToken))
        {
            if (progress.Error is { ValueKind: JsonValueKind.Object } error)
            {
                var text = error.TryGetProperty("message", out var value) ? value.GetString() : error.GetRawText();
                throw CreateException(HttpStatusCode.BadGateway, $"TabbyAPI kunne ikke indlæse {model}: {text}");
            }
        }
    }

    private async Task UnloadCurrentAsync(AiServerConnection connection, CancellationToken cancellationToken)
    {
        using var client = CreateClient(connection);
        using var response = await SendAsync(client, new HttpRequestMessage(HttpMethod.Post, OpenAiPath + "model/unload"), cancellationToken);
        if (response.StatusCode != HttpStatusCode.ServiceUnavailable)
        {
            await EnsureSuccessAsync(response, cancellationToken);
        }
    }

    private static string? BackendVersion(StatusResponseDto? status) =>
        status?.Backend is { Name: { } name, Version: { } version } ? $"{name} {version}" : null;
}
