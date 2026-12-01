using api.Infrastructure.AiAdapters.Dtos;
using api.Services.Ollama.Dtos.Models;
using api.Services.Ollama.Dtos.Server;

namespace api.Services.Ollama;

public partial class OllamaService
{
    /// <summary>
    /// Find automatisk: GET / svarer "Ollama is running" som ren tekst, og GET /api/version har versionen (kort timeout).
    /// null, hvis adressen ikke er en Ollama-server. KoboldCpp, LocalAI og SGLang efterligner Ollamas API (/api/version og /api/tags),
    /// men ikke svaret på /. Desuden sorteres KoboldCpp fra på Server-headeren og SGLang på sin digest i /api/tags.
    /// </summary>
    public async Task<AiServerProbeDto?> ProbeAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        try
        {
            using var client = CreateClient(connection, timeoutSeconds: 5);
            using (var root = await SendAsync(client, Request(HttpMethod.Get, string.Empty), cancellationToken))
            {
                if (!root.IsSuccessStatusCode || (await root.Content.ReadAsStringAsync(cancellationToken)).Trim() != "Ollama is running")
                {
                    return null;
                }
            }

            using var response = await SendAsync(client, Request(HttpMethod.Get, "api/version"), cancellationToken);
            if (!response.IsSuccessStatusCode || ImitatesOllama(response))
            {
                return null;
            }

            var version = await ReadJsonAsync<VersionResponseDto>(response, cancellationToken);
            if (string.IsNullOrWhiteSpace(version.Version))
            {
                return null;
            }

            using var tagsResponse = await SendAsync(client, Request(HttpMethod.Get, "api/tags"), cancellationToken);
            var tags = tagsResponse.IsSuccessStatusCode ? await ReadJsonAsync<TagsResponseDto>(tagsResponse, cancellationToken) : null;
            if (tags?.Models.Any(x => x.Digest?.StartsWith("sha256:sglang", StringComparison.Ordinal) == true) == true)
            {
                return null;
            }

            int? modelCount = tags?.Models.Count;
            return new AiServerProbeDto
            {
                ServerType = ServerType,
                DisplayName = DisplayName,
                BaseUrl = RootUrl(connection.BaseUrl),
                Version = version.Version,
                ModelCount = modelCount
            };
        }
        catch (OllamaException)
        {
            // Find automatisk prøver alle typer: en adresse, der ikke svarer som Ollama, er et forventet udfald.
            return null;
        }
    }

    /// <summary>Ollama sender ingen Server-header. KoboldCpp sender "KoboldCppServer 1" og svarer {"version":"0.7.0"} på /api/version.</summary>
    private static bool ImitatesOllama(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Server", out var values) && values.Any(x => x.Contains("KoboldCpp", StringComparison.OrdinalIgnoreCase));

    public async Task<AiServerInfoDto> GetInfoAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        using var client = CreateClient(connection);
        using var versionResponse = await SendAsync(client, Request(HttpMethod.Get, "api/version"), cancellationToken);
        await EnsureSuccessAsync(versionResponse, cancellationToken);
        var version = await ReadJsonAsync<VersionResponseDto>(versionResponse, cancellationToken);

        using var tagsResponse = await SendAsync(client, Request(HttpMethod.Get, "api/tags"), cancellationToken);
        await EnsureSuccessAsync(tagsResponse, cancellationToken);
        var tags = await ReadJsonAsync<TagsResponseDto>(tagsResponse, cancellationToken);

        return new AiServerInfoDto { Version = version.Version, ModelCount = tags.Models.Count };
    }
}
