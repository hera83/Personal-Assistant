using System.Net;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.Ollama.Dtos.Errors;
using api.Services.Ollama.Interfaces;

namespace api.Services.Ollama;

/// <summary>
/// Ollamas eget API (/api/...) som AI-adapter. Forbindelsen gives med ved hvert kald (aiservers.md regel 3),
/// og alle fejl bliver til OllamaException efter services.md regel 15.
/// </summary>
public partial class OllamaService(IHttpClientFactory httpClientFactory) : IOllamaService
{
    public string ServerType => AiServerTypes.Ollama;

    public string DisplayName => "Ollama";

    public AiServerCapabilities Capabilities =>
        AiServerCapabilities.Version | AiServerCapabilities.ListModels | AiServerCapabilities.ModelDetails |
        AiServerCapabilities.LoadedModels | AiServerCapabilities.Chat | AiServerCapabilities.Embeddings |
        AiServerCapabilities.PullModel | AiServerCapabilities.UpdateModel | AiServerCapabilities.DeleteModel |
        AiServerCapabilities.UnloadModel | AiServerCapabilities.ContextInfo | AiServerCapabilities.KeepLoaded |
        AiServerCapabilities.LoadModel | AiServerCapabilities.Tools | AiServerCapabilities.SpeechToText;

    // Ollama bruger snake_case (parameter_size, size_vram, keep_alive …).
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private HttpClient CreateClient(AiServerConnection connection, int? timeoutSeconds = null)
    {
        var baseUrl = RootUrl(connection.BaseUrl);
        if (!Uri.TryCreate(baseUrl + "/", UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new OllamaException(HttpStatusCode.BadRequest, "Adressen skal være en http- eller https-adresse, fx http://server:11434.");
        }

        var client = httpClientFactory.CreateClient(AiAdapterFactory.HttpClientName);
        client.BaseAddress = uri;
        client.Timeout = TimeSpan.FromSeconds(timeoutSeconds ?? connection.RequestTimeoutSeconds);
        if (!string.IsNullOrWhiteSpace(connection.ApiKey))
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", connection.ApiKey);
        }

        return client;
    }

    /// <summary>Ollamas eget API ligger i roden. Har administratoren skrevet /v1 på (det OpenAI-kompatible API), fjernes det.</summary>
    private static string RootUrl(string baseUrl)
    {
        var url = baseUrl.Trim().TrimEnd('/');
        return url.EndsWith("/v1", StringComparison.OrdinalIgnoreCase) ? url[..^3] : url;
    }

    // Alle kald går herigennem, så netværksfejl og timeouts bliver til 502/504 (services.md regel 15).
    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpRequestMessage message, CancellationToken cancellationToken,
        HttpCompletionOption completion = HttpCompletionOption.ResponseContentRead)
    {
        try
        {
            return await client.SendAsync(message, completion, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new OllamaException(HttpStatusCode.BadGateway, $"Kunne ikke forbinde til Ollama på {client.BaseAddress}: {ex.Message}");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new OllamaException(HttpStatusCode.GatewayTimeout,
                $"Ollama på {client.BaseAddress} svarede ikke inden for {client.Timeout.TotalSeconds:0} sekunder. Timeout styres af feltet Timeout på serveren.");
        }
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        var message = string.IsNullOrWhiteSpace(raw) ? $"Ollama svarede {(int)response.StatusCode}." : raw;
        try
        {
            message = JsonSerializer.Deserialize<ErrorResponseDto>(raw, Json)?.Error ?? message;
        }
        catch (JsonException)
        {
            // Body'en er ikke Ollamas fejlformat. Brug den rå tekst.
        }

        var endpoint = response.RequestMessage?.RequestUri?.AbsolutePath;
        throw response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => new OllamaException(HttpStatusCode.BadGateway,
                $"Ollama afviste API-nøglen på {endpoint} (feltet API-nøgle på serveren mangler, er ugyldig eller udløbet). Svar: {message}", response.StatusCode),
            HttpStatusCode.Forbidden => new OllamaException(HttpStatusCode.Forbidden,
                $"API-nøglen på serveren har ikke adgang til {endpoint} i Ollama. Svar: {message}", response.StatusCode),
            _ => new OllamaException(response.StatusCode, message, response.StatusCode)
        };
    }

    private static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        try
        {
            return JsonSerializer.Deserialize<T>(payload, Json) ?? throw new JsonException("Svaret var tomt.");
        }
        catch (JsonException ex)
        {
            throw new OllamaException(HttpStatusCode.BadGateway,
                $"Uventet svar fra Ollama på {response.RequestMessage?.RequestUri?.AbsolutePath}: kunne ikke læses som {typeof(T).Name}. {ex.Message}");
        }
    }

    /// <summary>Læser et streamet svar (én JSON pr. linje), mens det kommer.</summary>
    private static async IAsyncEnumerable<T> ReadLinesAsync<T>(HttpResponseMessage response, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        while (await ReadLineAsync(reader, response, cancellationToken) is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            T? item;
            try
            {
                item = JsonSerializer.Deserialize<T>(line, Json);
            }
            catch (JsonException ex)
            {
                throw new OllamaException(HttpStatusCode.BadGateway,
                    $"Uventet linje fra Ollama på {response.RequestMessage?.RequestUri?.AbsolutePath}: kunne ikke læses som {typeof(T).Name}. {ex.Message}");
            }

            if (item is not null)
            {
                yield return item;
            }
        }
    }

    /// <summary>Afbrydes forbindelsen midt i et streamet svar, er serveren ikke til at nå: 502 (services.md regel 15).</summary>
    private static async Task<string?> ReadLineAsync(StreamReader reader, HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return await reader.ReadLineAsync(cancellationToken);
        }
        catch (IOException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new OllamaException(HttpStatusCode.BadGateway,
                $"Forbindelsen til Ollama blev afbrudt under svaret på {response.RequestMessage?.RequestUri?.AbsolutePath}: {ex.Message}");
        }
    }

    private static HttpRequestMessage Request(HttpMethod method, string path, object? body = null) => new(method, path)
    {
        Content = body is null ? null : new StringContent(JsonSerializer.Serialize(body, Json), Encoding.UTF8, "application/json")
    };
}
