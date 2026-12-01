using System.Net;
using System.Runtime.CompilerServices;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.LmStudio.Dtos.Download;
using api.Services.LmStudio.Dtos.Load;
using api.Services.LmStudio.Dtos.Models;

namespace api.Services.LmStudio;

public partial class LmStudioService
{
    /// <summary>Hvor ofte en download læses. Testene sætter den kortere.</summary>
    public TimeSpan PollInterval { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>Modellerne med størrelse, parametre, kvantisering, maksimal kontekst og evner. Uden REST API v1: kun navnene fra /v1/models.</summary>
    public override async Task<List<AiModelDto>> ListModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var models = await GetJsonAsync<ModelsResponseDto>(connection, "api/v1/models", cancellationToken);
        if (models.Models is null)
        {
            return await base.ListModelsAsync(connection, cancellationToken);
        }

        return models.Models.Select(x => new AiModelDto
            {
                Name = x.Key,
                SizeBytes = x.SizeBytes,
                ParameterSize = x.ParamsString,
                Quantization = x.Quantization?.Name,
                Family = x.Architecture,
                ContextLength = x.MaxContextLength,
                Capabilities = ToCapabilities(x)
            })
            .OrderBy(x => x.Name)
            .ToList();
    }

    /// <summary>De indlæste modeller med det kontekstvindue, de er indlæst med. LM Studio oplyser ikke VRAM.</summary>
    public override async Task<List<AiLoadedModelDto>> ListLoadedModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var models = await GetJsonAsync<ModelsResponseDto>(connection, "api/v1/models", cancellationToken);
        return (models.Models ?? [])
            .SelectMany(model => model.LoadedInstances.Select(instance => new AiLoadedModelDto { Name = model.Key, ContextLength = instance.Config?.ContextLength }))
            .ToList();
    }

    /// <summary>Indlæser modellen med kontekstvinduet (POST /api/v1/models/load). Er den indlæst med et andet, fjernes den først.</summary>
    public override Task LoadModelAsync(AiServerConnection connection, AiLoadModelRequestDto request, CancellationToken cancellationToken = default) =>
        EnsureLoadedAsync(connection, request.Model, request.ContextLength, cancellationToken, unknownModelIsError: true);

    /// <summary>Fjerner alle modellens indlæste instanser (POST /api/v1/models/unload). En model, der ikke er indlæst, er allerede fjernet.</summary>
    public override async Task UnloadModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default)
    {
        var models = await GetJsonAsync<ModelsResponseDto>(connection, "api/v1/models", cancellationToken);
        foreach (var instance in models.Models?.FirstOrDefault(x => x.Key == model)?.LoadedInstances ?? [])
        {
            await SendWithoutResultAsync(connection, HttpMethod.Post, "api/v1/models/unload", new UnloadModelRequestDto { InstanceId = instance.Id }, cancellationToken);
        }
    }

    /// <summary>
    /// POST /api/v1/models/download med et katalog-id (fx "ibm/granite-4-micro") eller et link til Hugging Face, og fremdriften fra
    /// /api/v1/models/download/status/{job_id}, til den er færdig. LM Studio har intet API til at stoppe en download, så en annulleret
    /// operation stopper kun i appen.
    /// </summary>
    public override async IAsyncEnumerable<AiModelProgressDto> PullModelAsync(AiServerConnection connection, string model,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var job = await PostJsonAsync<DownloadJobDto>(connection, "api/v1/models/download", new DownloadRequestDto { Model = model }, cancellationToken);
        while (true)
        {
            switch (job.Status)
            {
                case "already_downloaded" or "completed":
                    yield return new AiModelProgressDto { Status = "success", CompletedBytes = job.TotalSizeBytes, TotalBytes = job.TotalSizeBytes, Done = true };
                    yield break;
                case "failed":
                    throw CreateException(HttpStatusCode.BadGateway, $"LM Studio kunne ikke hente {model}. Se LM Studio for detaljer.");
                case null when job.JobId is null:
                    throw CreateException(HttpStatusCode.BadGateway, $"LM Studio startede ikke overførslen af {model}.");
            }

            yield return new AiModelProgressDto { Status = job.Status ?? "downloading", CompletedBytes = job.DownloadedBytes, TotalBytes = job.TotalSizeBytes };
            await Task.Delay(PollInterval, cancellationToken);
            job = await GetJsonAsync<DownloadJobDto>(connection, "api/v1/models/download/status/" + Uri.EscapeDataString(job.JobId!), cancellationToken);
        }
    }

    /// <summary>
    /// Sørger for, at modellen er indlæst med kontekstvinduet (null: et hvilket som helst). Uden REST API v1 gør LM Studio det selv (JIT),
    /// og en model, LM Studio ikke kender, får sin fejl fra samtalen. MLX-modeller indlæses altid med deres eget kontekstvindue,
    /// så for dem er det nok, at modellen er indlæst.
    /// </summary>
    private async Task EnsureLoadedAsync(AiServerConnection connection, string model, int? contextLength, CancellationToken cancellationToken,
        bool unknownModelIsError = false)
    {
        var models = await GetJsonAsync<ModelsResponseDto>(connection, "api/v1/models", cancellationToken);
        if (models.Models is null)
        {
            return;
        }

        var entry = models.Models.FirstOrDefault(x => x.Key == model);
        if (entry is null && !unknownModelIsError)
        {
            return;
        }

        var instances = entry?.LoadedInstances ?? [];
        var loaded = entry?.Format == "mlx"
            ? instances.Count > 0
            : instances.Any(x => contextLength is null || x.Config?.ContextLength == contextLength);
        if (loaded)
        {
            return;
        }

        foreach (var instance in instances)
        {
            await SendWithoutResultAsync(connection, HttpMethod.Post, "api/v1/models/unload", new UnloadModelRequestDto { InstanceId = instance.Id }, cancellationToken);
        }

        await PostJsonAsync<LoadModelResponseDto>(connection, "api/v1/models/load", new LoadModelRequestDto { Model = model, ContextLength = contextLength }, cancellationToken);
    }

    /// <summary>LM Studio's evner som appens (AiModelCapabilities): llm er tekst, og alle llm-modeller kan kalde værktøjer i LM Studio.</summary>
    private static List<string> ToCapabilities(ModelItemDto model) => model.Type switch
    {
        "llm" => new[]
            {
                AiModelCapabilities.Completion,
                AiModelCapabilities.Tools,
                model.Capabilities?.Vision == true ? AiModelCapabilities.Vision : null,
                model.Capabilities?.Reasoning is not null ? AiModelCapabilities.Thinking : null
            }
            .OfType<string>()
            .ToList(),
        "embedding" => [AiModelCapabilities.Embedding],
        _ => []
    };
}
