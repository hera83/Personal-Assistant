using System.Net;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.OpenAiCompatible.Dtos.Errors;
using api.Services.OpenAiCompatible.Dtos.Models;
using api.Services.OpenAiCompatible.Interfaces;

namespace api.Services.OpenAiCompatible;

/// <summary>
/// Det OpenAI-kompatible API (/v1) som AI-adapter: modeller, samtale med streaming, værktøjskald og embeddings.
/// Den generiske type gemmes med /v1 i adressen, fx http://server:8000/v1.
/// Servertyper, der taler samme protokol (vLLM, LM Studio, llama.cpp …), arver klassen og tilføjer kun det særlige (aiservers.md regel 20):
/// de gemmes med serverens rod og sætter <see cref="OpenAiPath"/> til "v1/", og de kaster deres egen exception via <see cref="CreateException"/>.
/// </summary>
public partial class OpenAiCompatibleService(IHttpClientFactory httpClientFactory) : IOpenAiCompatibleService
{
    public virtual string ServerType => AiServerTypes.OpenAiCompatible;

    public virtual string DisplayName => "OpenAI-kompatibel";

    public virtual AiServerCapabilities Capabilities => AiServerCapabilities.ListModels | AiServerCapabilities.Chat | AiServerCapabilities.Embeddings | AiServerCapabilities.Tools;

    /// <summary>Stien til det OpenAI-kompatible API i forhold til serverens adresse. Tom for den generiske type, hvor /v1 står i adressen.</summary>
    protected virtual string OpenAiPath => string.Empty;

    /// <summary>Timeout for Find automatisk, så en adresse, der ikke svarer, opdages hurtigt.</summary>
    protected const int ProbeTimeoutSeconds = 5;

    protected static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>Find automatisk: GET models på adressen og på adressen med /v1. null, hvis ingen af dem svarer som et OpenAI-API.</summary>
    public virtual async Task<AiServerProbeDto?> ProbeAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var url = connection.BaseUrl.Trim().TrimEnd('/');
        var candidates = url.EndsWith("/v1", StringComparison.OrdinalIgnoreCase) ? [url] : new[] { url + "/v1", url };
        foreach (var candidate in candidates)
        {
            var models = await ProbeJsonAsync<ModelsResponseDto>(connection with { BaseUrl = candidate }, "models", cancellationToken);
            if (models is { IsModelList: true })
            {
                return new AiServerProbeDto { ServerType = ServerType, DisplayName = DisplayName, BaseUrl = candidate, ModelCount = models.Data.Count };
            }
        }

        return null;
    }

    public virtual async Task<AiServerInfoDto> GetInfoAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var models = await ListModelsAsync(connection, cancellationToken);
        return new AiServerInfoDto { Version = null, ModelCount = models.Count };
    }

    public virtual async Task<List<AiModelDto>> ListModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var models = await GetJsonAsync<ModelsResponseDto>(connection, OpenAiPath + "models", cancellationToken);
        return models.Data.Select(x => new AiModelDto { Name = x.Id }).OrderBy(x => x.Name).ToList();
    }

    public virtual Task<AiModelDetailsDto> GetModelDetailsAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default) =>
        throw NotSupported("modeldetaljer");

    public virtual Task<List<AiLoadedModelDto>> ListLoadedModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default) =>
        throw NotSupported("indlæste modeller");

    public virtual IAsyncEnumerable<AiModelProgressDto> PullModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default) =>
        throw NotSupported("download af modeller");

    public virtual Task DeleteModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default) =>
        throw NotSupported("sletning af modeller");

    public virtual Task UnloadModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default) =>
        throw NotSupported("fjernelse fra VRAM");

    public virtual Task LoadModelAsync(AiServerConnection connection, AiLoadModelRequestDto request, CancellationToken cancellationToken = default) =>
        throw NotSupported("indlæsning af modeller");

    /// <summary>Servertypens egen exception (aiservers.md regel 6). Alle fejl fra klassens hjælpere går herigennem.</summary>
    protected virtual AiServerException CreateException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null) =>
        new OpenAiCompatibleException(statusCode, message, upstreamStatusCode);

    /// <summary>En kapabilitet, servertypen ikke har: 501 (aiservers.md regel 2).</summary>
    protected AiServerException NotSupported(string what) =>
        CreateException(HttpStatusCode.NotImplemented, ServerType == AiServerTypes.OpenAiCompatible
            ? $"Det OpenAI-kompatible API understøtter ikke {what}."
            : $"{DisplayName} understøtter ikke {what}.");

    /// <summary>Serverens rod: adressen uden afsluttende / og /v1. Servertyper, der gemmes med roden, bruger den i Find automatisk.</summary>
    protected static string RootUrl(string baseUrl)
    {
        var url = baseUrl.Trim().TrimEnd('/');
        return url.EndsWith("/v1", StringComparison.OrdinalIgnoreCase) ? url[..^3] : url;
    }

    protected HttpClient CreateClient(AiServerConnection connection, int? timeoutSeconds = null)
    {
        if (!Uri.TryCreate(connection.BaseUrl.Trim().TrimEnd('/') + "/", UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw CreateException(HttpStatusCode.BadRequest, "Adressen skal være en http- eller https-adresse, fx http://server:8000.");
        }

        var client = httpClientFactory.CreateClient(AiAdapterFactory.HttpClientName);
        client.BaseAddress = uri;
        client.Timeout = TimeSpan.FromSeconds(timeoutSeconds ?? connection.RequestTimeoutSeconds);
        if (!string.IsNullOrWhiteSpace(connection.ApiKey))
        {
            ApplyApiKey(client, connection.ApiKey);
        }

        return client;
    }

    /// <summary>Nøglen sendes som Authorization: Bearer (aiservers.md regel 9). Servertyper, der kræver andet, overskriver den.</summary>
    protected virtual void ApplyApiKey(HttpClient client, string apiKey) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

    /// <summary>GET og JSON-svaret. Fejl oversættes efter services.md regel 15.</summary>
    protected async Task<T> GetJsonAsync<T>(AiServerConnection connection, string path, CancellationToken cancellationToken, int? timeoutSeconds = null)
    {
        using var client = CreateClient(connection, timeoutSeconds);
        using var response = await SendAsync(client, new HttpRequestMessage(HttpMethod.Get, path), cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await ReadJsonAsync<T>(response, cancellationToken);
    }

    /// <summary>
    /// GET og JSON-svaret, eller null, når stien ikke findes (404), fx et endpoint, der har skiftet navn mellem serverens versioner.
    /// Andre fejl oversættes efter services.md regel 15.
    /// </summary>
    protected async Task<T?> GetJsonIfFoundAsync<T>(AiServerConnection connection, string path, CancellationToken cancellationToken) where T : class
    {
        using var client = CreateClient(connection);
        using var response = await SendAsync(client, new HttpRequestMessage(HttpMethod.Get, path), cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response, cancellationToken);
        return await ReadJsonAsync<T>(response, cancellationToken);
    }

    /// <summary>POST med en JSON-body (eller ingen) og JSON-svaret.</summary>
    protected async Task<T> PostJsonAsync<T>(AiServerConnection connection, string path, object? body, CancellationToken cancellationToken, int? timeoutSeconds = null)
    {
        using var client = CreateClient(connection, timeoutSeconds);
        using var message = new HttpRequestMessage(HttpMethod.Post, path) { Content = body is null ? null : JsonContent(body) };
        using var response = await SendAsync(client, message, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await ReadJsonAsync<T>(response, cancellationToken);
    }

    /// <summary>Et kald, hvor kun statuskoden betyder noget.</summary>
    protected async Task SendWithoutResultAsync(AiServerConnection connection, HttpMethod method, string path, object? body, CancellationToken cancellationToken,
        int? timeoutSeconds = null)
    {
        using var client = CreateClient(connection, timeoutSeconds);
        using var message = new HttpRequestMessage(method, path) { Content = body is null ? null : JsonContent(body) };
        using var response = await SendAsync(client, message, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    /// <summary>
    /// Find automatisk: GET med kort timeout. null, når adressen ikke svarer, svarer med en fejl eller svarer med noget, der ikke kan læses som T.
    /// Find automatisk prøver alle typer, så et svar, der ikke passer, er et forventet udfald og ikke en fejl.
    /// </summary>
    protected async Task<T?> ProbeJsonAsync<T>(AiServerConnection connection, string path, CancellationToken cancellationToken) where T : class
    {
        try
        {
            using var client = CreateClient(connection, ProbeTimeoutSeconds);
            using var response = await SendAsync(client, new HttpRequestMessage(HttpMethod.Get, path), cancellationToken);
            return response.IsSuccessStatusCode ? await ReadJsonAsync<T>(response, cancellationToken) : null;
        }
        catch (AiServerException)
        {
            return null;
        }
    }

    /// <summary>
    /// Find automatisk, når svaret skal genkendes på mere end body'en: statuskoden, Server-headeren, body'en (null, når den ikke kan læses
    /// eller status ikke er 200-299) og den rå tekst (også for fejlsvar). null, når adressen ikke svarer.
    /// </summary>
    protected async Task<ProbeResponse<T>?> ProbeGetAsync<T>(AiServerConnection connection, string path, CancellationToken cancellationToken) where T : class
    {
        try
        {
            using var client = CreateClient(connection, ProbeTimeoutSeconds);
            using var response = await SendAsync(client, new HttpRequestMessage(HttpMethod.Get, path), cancellationToken);
            var server = response.Headers.TryGetValues("Server", out var values) ? string.Join(" ", values) : string.Empty;
            var payload = await response.Content.ReadAsStringAsync(cancellationToken);
            T? body = null;
            if (response.IsSuccessStatusCode)
            {
                try
                {
                    body = JsonSerializer.Deserialize<T>(payload, Json);
                }
                catch (JsonException)
                {
                    // Et svar, der ikke er JSON i det forventede format, betyder bare, at det ikke er denne servertype.
                }
            }

            return new ProbeResponse<T>(response.StatusCode, server, body, payload);
        }
        catch (AiServerException)
        {
            return null;
        }
    }

    /// <summary>Svaret på et GET i Find automatisk.</summary>
    protected sealed record ProbeResponse<T>(HttpStatusCode StatusCode, string Server, T? Body, string Text) where T : class;

    /// <summary>Find automatisk for svar, der ikke er JSON (fx Prometheus på /metrics): body'en ved status 200, ellers null.</summary>
    protected async Task<string?> ProbeTextAsync(AiServerConnection connection, string path, CancellationToken cancellationToken)
    {
        try
        {
            using var client = CreateClient(connection, ProbeTimeoutSeconds);
            using var response = await SendAsync(client, new HttpRequestMessage(HttpMethod.Get, path), cancellationToken);
            return response.IsSuccessStatusCode ? await response.Content.ReadAsStringAsync(cancellationToken) : null;
        }
        catch (AiServerException)
        {
            return null;
        }
    }

    // Alle kald går herigennem, så netværksfejl og timeouts bliver til 502/504 (services.md regel 15).
    protected async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpRequestMessage message, CancellationToken cancellationToken,
        HttpCompletionOption completion = HttpCompletionOption.ResponseContentRead)
    {
        try
        {
            return await client.SendAsync(message, completion, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw CreateException(HttpStatusCode.BadGateway, $"Kunne ikke forbinde til {client.BaseAddress}: {ex.Message}");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw CreateException(HttpStatusCode.GatewayTimeout,
                $"{client.BaseAddress} svarede ikke inden for {client.Timeout.TotalSeconds:0} sekunder. Timeout styres af feltet Timeout på serveren.");
        }
    }

    protected async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        var message = ReadErrorMessage(raw) ?? (string.IsNullOrWhiteSpace(raw) ? $"Serveren svarede {(int)response.StatusCode}." : raw);
        var endpoint = response.RequestMessage?.RequestUri?.AbsolutePath;
        if (IsKeyRejected(response.StatusCode, raw))
        {
            throw CreateException(HttpStatusCode.BadGateway,
                $"Serveren afviste API-nøglen på {endpoint} (feltet API-nøgle på serveren mangler, er ugyldig eller udløbet). Svar: {message}", response.StatusCode);
        }

        throw response.StatusCode == HttpStatusCode.Forbidden
            ? CreateException(HttpStatusCode.Forbidden, $"API-nøglen på serveren har ikke adgang til {endpoint}. Svar: {message}", response.StatusCode)
            : CreateException(response.StatusCode, message, response.StatusCode);
    }

    /// <summary>
    /// Afviste serveren nøglen (services.md regel 15: 502, ikke 401)? Standarden er 401. Servertyper, der svarer andet på en forkert nøgle
    /// (fx LiteLLM uden database: 400 no_db_connection), overskriver den.
    /// </summary>
    protected virtual bool IsKeyRejected(HttpStatusCode statusCode, string body) => statusCode == HttpStatusCode.Unauthorized;

    /// <summary>Fejlbeskeden fra et fejlsvar (formaterne står i ErrorResponseDto), eller null, når body'en ikke er et kendt fejlformat.</summary>
    protected static string? ReadErrorMessage(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        try
        {
            var error = JsonSerializer.Deserialize<ErrorResponseDto>(raw, Json);
            return TextOrMessage(error?.Error, "message") ?? TextOrMessage(error?.Detail, "msg") ?? error?.Message;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Feltet som tekst, eller tekstfeltet inde i det, når det er et objekt.</summary>
    private static string? TextOrMessage(JsonElement? element, string nestedName) => element switch
    {
        { ValueKind: JsonValueKind.String } text => text.GetString(),
        { ValueKind: JsonValueKind.Object } value when value.TryGetProperty(nestedName, out var nested) && nested.ValueKind == JsonValueKind.String => nested.GetString(),
        { ValueKind: JsonValueKind.Object } value when value.TryGetProperty("message", out var nested) && nested.ValueKind == JsonValueKind.String => nested.GetString(),
        _ => null
    };

    protected async Task<T> ReadJsonAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        try
        {
            return JsonSerializer.Deserialize<T>(payload, Json) ?? throw new JsonException("Svaret var tomt.");
        }
        catch (JsonException ex)
        {
            throw CreateException(HttpStatusCode.BadGateway,
                $"Uventet svar på {response.RequestMessage?.RequestUri?.AbsolutePath}: kunne ikke læses som {typeof(T).Name}. {ex.Message}");
        }
    }

    /// <summary>Læser server-sent events ("data: {...}") til "data: [DONE]".</summary>
    protected async IAsyncEnumerable<T> ReadEventsAsync<T>(HttpResponseMessage response, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        while (await ReadLineAsync(reader, response, cancellationToken) is { } line)
        {
            if (!line.StartsWith("data:", StringComparison.Ordinal))
            {
                continue;
            }

            var data = line[5..].Trim();
            if (data == "[DONE]")
            {
                yield break;
            }

            T? item;
            try
            {
                item = JsonSerializer.Deserialize<T>(data, Json);
            }
            catch (JsonException ex)
            {
                throw CreateException(HttpStatusCode.BadGateway,
                    $"Uventet linje på {response.RequestMessage?.RequestUri?.AbsolutePath}: kunne ikke læses som {typeof(T).Name}. {ex.Message}");
            }

            if (item is not null)
            {
                yield return item;
            }
        }
    }

    /// <summary>Afbrydes forbindelsen midt i et streamet svar, er serveren ikke til at nå: 502 (services.md regel 15).</summary>
    protected async Task<string?> ReadLineAsync(StreamReader reader, HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return await reader.ReadLineAsync(cancellationToken);
        }
        catch (IOException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw CreateException(HttpStatusCode.BadGateway,
                $"Forbindelsen blev afbrudt under svaret på {response.RequestMessage?.RequestUri?.AbsolutePath}: {ex.Message}");
        }
    }

    protected static StringContent JsonContent(object body) => new(JsonSerializer.Serialize(body, body.GetType(), Json), Encoding.UTF8, "application/json");
}
