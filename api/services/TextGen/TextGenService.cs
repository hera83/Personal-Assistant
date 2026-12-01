using System.Net;
using System.Runtime.CompilerServices;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.OpenAiCompatible;
using api.Services.OpenAiCompatible.Dtos.Chat;
using api.Services.TextGen.Dtos.Load;
using api.Services.TextGen.Dtos.Models;
using api.Services.TextGen.Dtos.Server;
using api.Services.TextGen.Interfaces;

namespace api.Services.TextGen;

/// <summary>
/// TextGen, tidligere text-generation-webui (aiservers.md regel 20): samtale og værktøjer over det OpenAI-kompatible API under /v1 (arvet),
/// modellerne på disken, indlæsning med kontekstvindue og fjernelse over /v1/internal. Én model ad gangen, og før samtalen indlæses rollens
/// model, hvis en anden er indlæst. Liste, indlæsning og fjernelse kræver admin-nøglen, ellers melder GetInfoAsync det (aiservers.md regel 21).
/// TextGen oplyser hverken version, kontekstvindue, størrelse eller evner. Embeddings kommer fra en separat model og ikke fra serverens
/// modeller, så adapteren tilbyder dem ikke. Adressen gemmes med serverens rod, fx http://server:5000.
/// </summary>
public class TextGenService(IHttpClientFactory httpClientFactory) : OpenAiCompatibleService(httpClientFactory), ITextGenService
{
    private const AiServerCapabilities AdminOnly = AiServerCapabilities.LoadModel | AiServerCapabilities.UnloadModel | AiServerCapabilities.ContextInfo;

    /// <summary>En indlæsning blokerer hele TextGen's API, til den er færdig, så den får lang tid.</summary>
    private const int LoadTimeoutSeconds = 15 * 60;

    public override string ServerType => AiServerTypes.TextGen;

    public override string DisplayName => "TextGen (text-generation-webui)";

    public override AiServerCapabilities Capabilities => AiServerCapabilities.ListModels | AiServerCapabilities.LoadedModels | AiServerCapabilities.Chat |
                                                         AiServerCapabilities.Tools | AdminOnly;

    protected override string OpenAiPath => "v1/";

    protected override AiServerException CreateException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null) =>
        new TextGenException(statusCode, message, upstreamStatusCode);

    /// <summary>
    /// Find automatisk: /v1/internal/model/info har model_name og lora_names. Kræver TextGen en nøgle (401), genkendes den på det åbne
    /// /openapi.json med TextGen's egne stier.
    /// </summary>
    public override async Task<AiServerProbeDto?> ProbeAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var root = connection with { BaseUrl = RootUrl(connection.BaseUrl) };
        var info = await ProbeGetAsync<ModelInfoResponseDto>(root, OpenAiPath + "internal/model/info", cancellationToken);
        var recognized = info?.Body is { ModelName: not null, LoraNames: not null } ||
                         (info?.StatusCode == HttpStatusCode.Unauthorized && await HasTextGenRoutesAsync(root, cancellationToken));
        if (!recognized)
        {
            return null;
        }

        var list = await ProbeJsonAsync<ModelListResponseDto>(root, OpenAiPath + "internal/model/list", cancellationToken);
        return new AiServerProbeDto { ServerType = ServerType, DisplayName = DisplayName, BaseUrl = root.BaseUrl, ModelCount = list?.ModelNames.Count };
    }

    /// <summary>TextGen har ingen version. Uden admin-nøglen kan modellerne hverken ses, indlæses eller fjernes fra appen.</summary>
    public override async Task<AiServerInfoDto> GetInfoAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var list = await AdminListAsync(connection, cancellationToken);
        if (list is not null)
        {
            return new AiServerInfoDto { ModelCount = list.ModelNames.Count };
        }

        var models = await base.ListModelsAsync(connection, cancellationToken);
        return new AiServerInfoDto
        {
            ModelCount = models.Count,
            Capabilities = Capabilities & ~AdminOnly,
            Note = "Nøglen på serveren er ikke TextGen's admin-nøgle (--admin-key), så appen kan kun se den indlæste model og kan ikke skifte model."
        };
    }

    /// <summary>Modellerne på disken (med admin-nøglen), ellers kun den indlæste. Kontekstvindue, størrelse og evner oplyses ikke.</summary>
    public override async Task<List<AiModelDto>> ListModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var list = await AdminListAsync(connection, cancellationToken);
        return list is null
            ? await base.ListModelsAsync(connection, cancellationToken)
            : list.ModelNames.Select(x => new AiModelDto { Name = x }).OrderBy(x => x.Name).ToList();
    }

    /// <summary>Den indlæste model. model_name er teksten "None", når ingen model er indlæst.</summary>
    public override async Task<List<AiLoadedModelDto>> ListLoadedModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var info = await GetJsonAsync<ModelInfoResponseDto>(connection, OpenAiPath + "internal/model/info", cancellationToken);
        return info.ModelName is null or "None" ? [] : [new AiLoadedModelDto { Name = info.ModelName }];
    }

    public override Task LoadModelAsync(AiServerConnection connection, AiLoadModelRequestDto request, CancellationToken cancellationToken = default) =>
        EnsureLoadedAsync(connection, request.Model, request.ContextLength, cancellationToken);

    /// <summary>POST /v1/internal/model/unload, kun når modellen er den indlæste, så en anden model ikke fjernes.</summary>
    public override async Task UnloadModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default)
    {
        var loaded = await ListLoadedModelsAsync(connection, cancellationToken);
        if (loaded.Any(x => x.Name == model))
        {
            await SendWithoutResultAsync(connection, HttpMethod.Post, OpenAiPath + "internal/model/unload", null, cancellationToken, LoadTimeoutSeconds);
        }
    }

    /// <summary>TextGen bruger den indlæste model, uanset feltet model, så rollens model indlæses først, hvis en anden er indlæst.</summary>
    public override async IAsyncEnumerable<AiChatChunkDto> ChatStreamAsync(AiServerConnection connection, AiChatRequestDto request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await EnsureLoadedAsync(connection, request.Model, request.ContextLength, cancellationToken);
        await foreach (var chunk in base.ChatStreamAsync(connection, request, cancellationToken))
        {
            yield return chunk;
        }
    }

    /// <summary>Embeddings i TextGen kommer fra en separat sentence-transformers-model og ikke fra serverens modeller: 501.</summary>
    public override Task<AiEmbeddingResultDto> EmbedAsync(AiServerConnection connection, AiEmbeddingRequestDto request, CancellationToken cancellationToken = default) =>
        throw NotSupported("embeddings fra serverens modeller");

    /// <summary>Tænkning slås fra med TextGen's enable_thinking.</summary>
    protected override void PrepareChatRequest(ChatCompletionRequestDto body, AiChatRequestDto request)
    {
        if (request.Think == false)
        {
            body.EnableThinking = false;
        }
    }

    /// <summary>
    /// Er modellen den indlæste og klar, sker der intet. TextGen viser ikke kontekstvinduet, så det kan ikke sammenlignes. Ellers indlæses
    /// modellen med POST /v1/internal/model/load og args.ctx_size (n_ctx og max_seq_len ignoreres). TextGen kan svare "OK", selvom llama.cpp
    /// ikke fik modellen indlæst, så den tjekkes bagefter.
    /// </summary>
    private async Task EnsureLoadedAsync(AiServerConnection connection, string model, int? contextLength, CancellationToken cancellationToken)
    {
        var info = await GetJsonAsync<ModelInfoResponseDto>(connection, OpenAiPath + "internal/model/info", cancellationToken);
        if (info.ModelName == model && await IsReadyAsync(connection, cancellationToken))
        {
            return;
        }

        using (var client = CreateClient(connection, LoadTimeoutSeconds))
        using (var message = new HttpRequestMessage(HttpMethod.Post, OpenAiPath + "internal/model/load")
               {
                   Content = JsonContent(new LoadModelRequestDto { ModelName = model, Args = new LoadArgsDto { CtxSize = contextLength } })
               })
        using (var response = await SendAsync(client, message, cancellationToken))
        {
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                throw CreateException(HttpStatusCode.BadGateway,
                    $"TextGen afviste at indlæse {model}: feltet API-nøgle på serveren skal være TextGen's admin-nøgle (--admin-key), for at appen kan skifte model.",
                    response.StatusCode);
            }

            await EnsureSuccessAsync(response, cancellationToken);
        }

        if (!await IsReadyAsync(connection, cancellationToken))
        {
            throw CreateException(HttpStatusCode.BadGateway, $"TextGen svarede OK, men {model} blev ikke indlæst. Se TextGen's log.");
        }
    }

    /// <summary>POST /v1/internal/token-count svarer 200, når en model er indlæst, og 500 ("No tokenizer is loaded"), når ingen er.</summary>
    private async Task<bool> IsReadyAsync(AiServerConnection connection, CancellationToken cancellationToken)
    {
        using var client = CreateClient(connection);
        using var message = new HttpRequestMessage(HttpMethod.Post, OpenAiPath + "internal/token-count") { Content = JsonContent(new TokenCountRequestDto { Text = "a" }) };
        using var response = await SendAsync(client, message, cancellationToken);
        return response.IsSuccessStatusCode;
    }

    /// <summary>/v1/internal/model/list, eller null, når nøglen ikke er admin-nøglen (401 eller 403).</summary>
    private async Task<ModelListResponseDto?> AdminListAsync(AiServerConnection connection, CancellationToken cancellationToken)
    {
        using var client = CreateClient(connection);
        using var response = await SendAsync(client, new HttpRequestMessage(HttpMethod.Get, OpenAiPath + "internal/model/list"), cancellationToken);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            return null;
        }

        await EnsureSuccessAsync(response, cancellationToken);
        return await ReadJsonAsync<ModelListResponseDto>(response, cancellationToken);
    }

    /// <summary>GET /openapi.json er åben, også når TextGen kræver en nøgle: FastAPI's dokument med TextGen's egne stier.</summary>
    private async Task<bool> HasTextGenRoutesAsync(AiServerConnection root, CancellationToken cancellationToken)
    {
        var document = await ProbeJsonAsync<OpenApiDocumentDto>(root, "openapi.json", cancellationToken);
        return document is not null && document.Paths.ContainsKey("/v1/internal/model/info") && document.Paths.ContainsKey("/v1/internal/model/load");
    }
}
