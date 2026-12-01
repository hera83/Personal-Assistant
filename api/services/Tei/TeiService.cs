using System.Net;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.OpenAiCompatible;
using api.Services.Tei.Dtos.Server;
using api.Services.Tei.Interfaces;

namespace api.Services.Tei;

/// <summary>
/// Hugging Face Text Embeddings Inference (aiservers.md regel 20): embeddings over det OpenAI-kompatible /v1/embeddings (arvet) og modellen,
/// dens type og største input fra /info. TEI har ingen samtale og ingen /v1/models. Én proces serverer én model. En reranker eller
/// classifier kan appen ikke bruge (aiservers.md regel 21). Adressen gemmes med serverens rod, fx http://server:8080 (Docker) eller http://server:3000.
/// </summary>
public class TeiService(IHttpClientFactory httpClientFactory) : OpenAiCompatibleService(httpClientFactory), ITeiService
{
    public override string ServerType => AiServerTypes.Tei;

    public override string DisplayName => "Hugging Face TEI";

    public override AiServerCapabilities Capabilities =>
        AiServerCapabilities.ListModels | AiServerCapabilities.LoadedModels | AiServerCapabilities.Embeddings | AiServerCapabilities.Version;

    protected override string OpenAiPath => "v1/";

    protected override AiServerException CreateException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null) =>
        new TeiException(statusCode, message, upstreamStatusCode);

    /// <summary>
    /// Find automatisk: /info med model_type og max_input_length og uden router (som TGI har). Kræver /info en nøgle, genkendes TEI på
    /// titlen i /api-doc/openapi.json, som altid er åben.
    /// </summary>
    public override async Task<AiServerProbeDto?> ProbeAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var root = connection with { BaseUrl = RootUrl(connection.BaseUrl) };
        var info = await ProbeJsonAsync<InfoResponseDto>(root, "info", cancellationToken);
        if (info is { ModelType: not null, MaxInputLength: > 0, Router: null })
        {
            return new AiServerProbeDto { ServerType = ServerType, DisplayName = DisplayName, BaseUrl = root.BaseUrl, Version = info.Version, ModelCount = 1 };
        }

        var document = await ProbeJsonAsync<OpenApiDocumentDto>(root, "api-doc/openapi.json", cancellationToken);
        return document?.Info?.Title == "Text Embeddings Inference"
            ? new AiServerProbeDto { ServerType = ServerType, DisplayName = DisplayName, BaseUrl = root.BaseUrl, Version = document.Info.Version }
            : null;
    }

    /// <summary>Versionen. Kører serveren en reranker eller classifier, kan den ikke lave embeddings til appen.</summary>
    public override async Task<AiServerInfoDto> GetInfoAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var info = await GetJsonAsync<InfoResponseDto>(connection, "info", cancellationToken);
        return info.ModelType?.Embedding is not null
            ? new AiServerInfoDto { Version = info.Version, ModelCount = 1 }
            : new AiServerInfoDto
            {
                Version = info.Version,
                ModelCount = 1,
                Capabilities = Capabilities & ~AiServerCapabilities.Embeddings,
                Note = "Serveren kører en reranker eller classifier, som appen ikke bruger. Start TEI med en embeddings-model."
            };
    }

    /// <summary>Den ene model med den største input som kontekstvindue.</summary>
    public override async Task<List<AiModelDto>> ListModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var info = await GetJsonAsync<InfoResponseDto>(connection, "info", cancellationToken);
        return
        [
            new AiModelDto
            {
                Name = info.ServedModelName ?? info.ModelId,
                ContextLength = info.MaxInputLength,
                Capabilities = info.ModelType?.Embedding is not null ? [AiModelCapabilities.Embedding] : []
            }
        ];
    }

    /// <summary>Modellen er altid indlæst. VRAM oplyses ikke.</summary>
    public override async Task<List<AiLoadedModelDto>> ListLoadedModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var info = await GetJsonAsync<InfoResponseDto>(connection, "info", cancellationToken);
        return [new AiLoadedModelDto { Name = info.ServedModelName ?? info.ModelId, ContextLength = info.MaxInputLength }];
    }

    public override IAsyncEnumerable<AiChatChunkDto> ChatStreamAsync(AiServerConnection connection, AiChatRequestDto request, CancellationToken cancellationToken = default) =>
        throw NotSupported("samtale");
}
