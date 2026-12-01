using System.Runtime.CompilerServices;
using System.Text.Json;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.Ollama.Dtos.Models;

namespace api.Services.Ollama;

public partial class OllamaService
{
    public async Task<List<AiModelDto>> ListModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        using var client = CreateClient(connection);
        using var response = await SendAsync(client, Request(HttpMethod.Get, "api/tags"), cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        var tags = await ReadJsonAsync<TagsResponseDto>(response, cancellationToken);
        return tags.Models
            .Select(x => new AiModelDto
            {
                Name = x.Name,
                SizeBytes = x.Size,
                ParameterSize = x.Details?.ParameterSize,
                Quantization = x.Details?.QuantizationLevel,
                Family = x.Details?.Family,
                ModifiedAt = x.ModifiedAt,
                ContextLength = x.Details?.ContextLength,
                Capabilities = x.Capabilities ?? []
            })
            .OrderBy(x => x.Name)
            .ToList();
    }

    public async Task<AiModelDetailsDto> GetModelDetailsAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default)
    {
        using var client = CreateClient(connection);
        using var response = await SendAsync(client, Request(HttpMethod.Post, "api/show", new ShowRequestDto { Model = model }), cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        var show = await ReadJsonAsync<ShowResponseDto>(response, cancellationToken);

        // Kontekstlængden står under "<arkitektur>.context_length", fx "gemma4.context_length".
        int? contextLength = null;
        foreach (var (key, value) in show.ModelInfo ?? [])
        {
            if (key.EndsWith(".context_length", StringComparison.Ordinal) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var length))
            {
                contextLength = length;
            }
        }

        return new AiModelDetailsDto
        {
            Name = model,
            Capabilities = show.Capabilities,
            ContextLength = contextLength,
            ParameterSize = show.Details?.ParameterSize,
            Quantization = show.Details?.QuantizationLevel,
            Family = show.Details?.Family,
            KvLayout = KvLayoutFrom(show.ModelInfo)
        };
    }

    public async Task<List<AiLoadedModelDto>> ListLoadedModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        using var client = CreateClient(connection);
        using var response = await SendAsync(client, Request(HttpMethod.Get, "api/ps"), cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        var ps = await ReadJsonAsync<PsResponseDto>(response, cancellationToken);
        return ps.Models
            .Select(x => new AiLoadedModelDto
            {
                Name = x.Name,
                SizeBytes = x.Size,
                SizeVramBytes = x.SizeVram,
                ContextLength = x.ContextLength,
                ExpiresAt = x.ExpiresAt
            })
            .ToList();
    }

    /// <summary>
    /// POST /api/pull med streaming. Ollama melder fremdrift pr. fil (digest), så de lægges sammen til én samlet fremdrift.
    /// En opdatering er samme kald på et tag, der findes: kun ændrede lag hentes.
    /// </summary>
    public async IAsyncEnumerable<AiModelProgressDto> PullModelAsync(AiServerConnection connection, string model, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var client = CreateClient(connection);
        using var response = await SendAsync(client, Request(HttpMethod.Post, "api/pull", new PullRequestDto { Model = model }), cancellationToken,
            HttpCompletionOption.ResponseHeadersRead);
        await EnsureSuccessAsync(response, cancellationToken);

        var totals = new Dictionary<string, long>();
        var completed = new Dictionary<string, long>();
        await foreach (var line in ReadLinesAsync<PullProgressDto>(response, cancellationToken))
        {
            if (!string.IsNullOrEmpty(line.Error))
            {
                throw new OllamaException(System.Net.HttpStatusCode.BadGateway, $"Ollama kunne ikke hente {model}: {line.Error}");
            }

            if (line.Digest is not null && line.Total is > 0)
            {
                totals[line.Digest] = line.Total.Value;
                completed[line.Digest] = line.Completed ?? completed.GetValueOrDefault(line.Digest);
            }

            // Små lag melder ofte kun total. Når Ollama svarer success, er alle lag hentet.
            var done = line.Status == "success";
            long? total = totals.Count == 0 ? null : totals.Values.Sum();
            yield return new AiModelProgressDto
            {
                Status = line.Status ?? string.Empty,
                CompletedBytes = done ? total : totals.Count == 0 ? null : completed.Values.Sum(),
                TotalBytes = total,
                Done = done
            };
        }
    }

    public async Task DeleteModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default)
    {
        using var client = CreateClient(connection);
        using var response = await SendAsync(client, Request(HttpMethod.Delete, "api/delete", new DeleteRequestDto { Model = model }), cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task UnloadModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default)
    {
        using var client = CreateClient(connection);
        using var response = await SendAsync(client, Request(HttpMethod.Post, "api/generate", new UnloadRequestDto { Model = model, KeepAlive = 0 }), cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    /// <summary>POST /api/generate uden prompt indlæser modellen med num_ctx og keep_alive og svarer, når den er klar (done_reason "load").</summary>
    public async Task LoadModelAsync(AiServerConnection connection, AiLoadModelRequestDto request, CancellationToken cancellationToken = default)
    {
        using var client = CreateClient(connection);
        using var response = await SendAsync(client, Request(HttpMethod.Post, "api/generate", new LoadRequestDto
        {
            Model = request.Model,
            KeepAlive = request.KeepAlive,
            Options = request.ContextLength is null ? null : new LoadOptionsDto { NumCtx = request.ContextLength }
        }), cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }
}
