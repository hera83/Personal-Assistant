using System.Globalization;
using System.Net;
using System.Runtime.CompilerServices;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.LlamaCpp.Dtos.Models;
using api.Services.LlamaCpp.Dtos.Router;

namespace api.Services.LlamaCpp;

public partial class LlamaCppService
{
    /// <summary>Hvor ofte routerens tilstand læses under indlæsning og download. Testene sætter den kortere.</summary>
    public TimeSpan PollInterval { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Modellerne med kontekst, størrelse og kvantisering. Kontekstvinduet er det indlæste (meta.n_ctx), ellers modellens maksimum.
    /// Evnerne oplyses ikke (fx om en model er til embeddings), så de vælges i hånden, når modellen aktiveres.
    /// </summary>
    public override async Task<List<AiModelDto>> ListModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var models = await GetJsonAsync<ModelsResponseDto>(connection, OpenAiPath + "models", cancellationToken);
        return models.Data.Select(x => new AiModelDto
            {
                Name = x.Id,
                SizeBytes = x.Meta?.Size,
                ParameterSize = FormatParameters(x.Meta?.NParams),
                Quantization = x.Meta?.Ftype,
                ContextLength = x.Meta?.NCtx is > 0 ? x.Meta.NCtx : x.ContextLength ?? x.Meta?.NCtxTrain
            })
            .OrderBy(x => x.Name)
            .ToList();
    }

    /// <summary>
    /// De indlæste modeller med det kontekstvindue, de er indlæst med. VRAM kendes kun i routertilstand med --models-memory-margin;
    /// ellers er størrelsen ukendt, fordi meta.size kun er vægtene uden KV-cache.
    /// </summary>
    public override async Task<List<AiLoadedModelDto>> ListLoadedModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var models = await GetJsonAsync<ModelsResponseDto>(connection, OpenAiPath + "models", cancellationToken);
        return models.Data
            .Where(x => x.Status is null ? x.Meta is not null : x.Status.Value == "loaded")
            .Select(x =>
            {
                var devices = x.Memory?.Effective?.Devices ?? [];
                return new AiLoadedModelDto
                {
                    Name = x.Id,
                    ContextLength = x.Meta?.NCtx ?? x.Memory?.Effective?.NCtx,
                    SizeBytes = devices.Count == 0 ? null : devices.Sum(d => d.Model + d.Context + d.Compute),
                    SizeVramBytes = devices.Count == 0 ? null : devices.Where(d => d.Kind == "device").Sum(d => d.Model + d.Context + d.Compute)
                };
            })
            .ToList();
    }

    /// <summary>
    /// Routertilstand: POST /models/load og vent, til modellen er indlæst (højst serverens timeout). Kontekstvinduet sættes i serverens
    /// preset-fil og kan ikke sendes med. Er modellen allerede indlæst, sker der ingenting.
    /// </summary>
    public override async Task LoadModelAsync(AiServerConnection connection, AiLoadModelRequestDto request, CancellationToken cancellationToken = default)
    {
        var status = (await FindRouterModelAsync(connection, request.Model, cancellationToken))?.Status?.Value;
        if (status == "loaded")
        {
            return;
        }

        if (status != "loading")
        {
            await RouterActionAsync(connection, "models/load", request.Model, "model is already running", cancellationToken);
        }

        var deadline = DateTime.UtcNow.AddSeconds(connection.RequestTimeoutSeconds);
        while (true)
        {
            var model = await FindRouterModelAsync(connection, request.Model, cancellationToken);
            switch (model?.Status)
            {
                case { Value: "loaded" }:
                    return;
                case { Failed: true }:
                    throw CreateException(HttpStatusCode.BadGateway,
                        $"llama.cpp kunne ikke indlæse {request.Model} (exit code {model.Status.ExitCode}). Se serverens log.");
                case null:
                    throw CreateException(HttpStatusCode.NotFound, $"Modellen {request.Model} findes ikke på serveren.");
            }

            if (DateTime.UtcNow >= deadline)
            {
                throw CreateException(HttpStatusCode.GatewayTimeout,
                    $"{request.Model} var ikke indlæst efter {connection.RequestTimeoutSeconds} sekunder. Timeout styres af feltet Timeout på serveren.");
            }

            await Task.Delay(PollInterval, cancellationToken);
        }
    }

    /// <summary>Routertilstand: POST /models/unload. En model, der ikke kører, er allerede fjernet.</summary>
    public override Task UnloadModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default) =>
        RouterActionAsync(connection, "models/unload", model, "model is not running", cancellationToken);

    /// <summary>
    /// Routertilstand: POST /models henter fra Hugging Face (fx "ggml-org/gemma-3-4b-it-GGUF:Q4_K_M") og svarer med det samme.
    /// Fremdriften læses af modellens status, til den ikke længere er "downloading". Annulleres operationen, sættes overførslen på pause.
    /// </summary>
    public override async IAsyncEnumerable<AiModelProgressDto> PullModelAsync(AiServerConnection connection, string model,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await PostJsonAsync<SuccessResponseDto>(connection, "models", new RouterModelRequestDto { Model = model }, cancellationToken);
        var finished = false;
        try
        {
            var missing = 0;
            while (true)
            {
                var entry = await FindRouterModelAsync(connection, model, cancellationToken);
                if (entry?.Status is { Value: "downloading" } downloading)
                {
                    var files = downloading.Progress?.Values.ToList() ?? [];
                    yield return new AiModelProgressDto
                    {
                        Status = "downloading",
                        CompletedBytes = files.Count == 0 ? null : files.Sum(x => x.Done),
                        TotalBytes = files.Count == 0 ? null : files.Sum(x => x.Total)
                    };
                }
                else if (entry?.Status is { Value: "incomplete" })
                {
                    throw CreateException(HttpStatusCode.BadGateway, $"llama.cpp stoppede overførslen af {model}, før den var færdig. Se serverens log.");
                }
                else if (entry is not null)
                {
                    finished = true;
                    yield return new AiModelProgressDto { Status = "success", Done = true };
                    yield break;
                }
                else if (++missing > 10)
                {
                    throw CreateException(HttpStatusCode.BadGateway, $"llama.cpp viser ikke {model} på listen, efter at overførslen blev startet.");
                }

                await Task.Delay(PollInterval, cancellationToken);
            }
        }
        finally
        {
            if (!finished && cancellationToken.IsCancellationRequested)
            {
                await PauseDownloadAsync(connection, model);
            }
        }
    }

    /// <summary>Routertilstand: DELETE /models?model=. Kun modeller i cachen kan slettes, ikke modeller fra serverens preset eller mappe.</summary>
    public override Task DeleteModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default) =>
        SendWithoutResultAsync(connection, HttpMethod.Delete, "models?model=" + Uri.EscapeDataString(model), null, cancellationToken);

    private async Task<ModelItemDto?> FindRouterModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken) =>
        (await GetJsonAsync<ModelsResponseDto>(connection, OpenAiPath + "models", cancellationToken)).Data.FirstOrDefault(x => x.Id == model);

    /// <summary>POST til routeren. Svarer den 400 med beskeden alreadyDone (fx "model is already running"), er handlingen allerede sket.</summary>
    private async Task RouterActionAsync(AiServerConnection connection, string path, string model, string alreadyDone, CancellationToken cancellationToken)
    {
        using var client = CreateClient(connection);
        using var message = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent(new RouterModelRequestDto { Model = model }) };
        using var response = await SendAsync(client, message, cancellationToken);
        if (response.StatusCode == HttpStatusCode.BadRequest &&
            ReadErrorMessage(await response.Content.ReadAsStringAsync(cancellationToken)) is { } error &&
            error.Contains(alreadyDone, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        await EnsureSuccessAsync(response, cancellationToken);
    }

    /// <summary>
    /// Sætter en annulleret overførsel på pause (/models/unload). Det sker efter annulleringen, så det må ikke kaste en ny fejl:
    /// annulleringen skal stå som resultatet. Modellen står derefter som "incomplete" og kan slettes.
    /// </summary>
    private async Task PauseDownloadAsync(AiServerConnection connection, string model)
    {
        try
        {
            await RouterActionAsync(connection, "models/unload", model, "model is not running", CancellationToken.None);
        }
        catch (AiServerException)
        {
            // Serveren kan ikke nås lige nu. Overførslen fortsætter så på serveren, men operationen er stadig annulleret i appen.
        }
    }

    /// <summary>Antal parametre som "8.0B" eller "440M" (som Ollama), eller null.</summary>
    private static string? FormatParameters(long? parameters) => parameters switch
    {
        null or <= 0 => null,
        >= 1_000_000_000 => (parameters.Value / 1e9).ToString("0.0", CultureInfo.InvariantCulture) + "B",
        _ => (parameters.Value / 1e6).ToString("0", CultureInfo.InvariantCulture) + "M"
    };
}
