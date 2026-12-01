using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using api.Services.SearXng.Dtos.Common;
using api.Services.SearXng.Dtos.Config;
using api.Services.SearXng.Dtos.Search;
using api.Services.SearXng.Interfaces;

namespace api.Services.SearXng;

/// <summary>
/// SearXNG's JSON-API (light pattern med HTTP). Adressen, nøglen og timeoutet gives med ved hvert kald (connections.md), så klienten
/// har ingen fast BaseAddress. Den navngivne klient HttpClientName har kort connect-timeout og følger ikke redirects (connections.md
/// regel 7 og 11). Fejl oversættes efter services.md regel 15.
/// </summary>
public class SearXngService(IHttpClientFactory httpClientFactory) : ISearXngService
{
    public const string HttpClientName = "WebSearch";

    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public async Task<ConfigResponseDto> GetConfigAsync(SearXngConnectionDto connection, CancellationToken cancellationToken = default)
    {
        using var client = CreateClient(connection);
        using var response = await SendAsync(client, new HttpRequestMessage(HttpMethod.Get, "config"), cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await ReadJsonAsync<ConfigResponseDto>(response, cancellationToken);
    }

    public async Task<SearchResponseDto> SearchAsync(SearXngConnectionDto connection, SearchRequestDto request, CancellationToken cancellationToken = default)
    {
        using var client = CreateClient(connection);
        var query = string.Join("&",
            $"q={Uri.EscapeDataString(request.Query)}",
            "format=json",
            $"language={Uri.EscapeDataString(request.Language)}",
            $"safesearch={Math.Clamp(request.SafeSearch, 0, 2).ToString(CultureInfo.InvariantCulture)}",
            $"pageno={Math.Max(1, request.PageNumber).ToString(CultureInfo.InvariantCulture)}");
        using var response = await SendAsync(client, new HttpRequestMessage(HttpMethod.Get, "search?" + query), cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await ReadJsonAsync<SearchResponseDto>(response, cancellationToken);
    }

    private HttpClient CreateClient(SearXngConnectionDto connection)
    {
        if (string.IsNullOrWhiteSpace(connection.BaseUrl))
        {
            throw new SearXngException(HttpStatusCode.InternalServerError, "Adressen på søgetjenesten mangler. Sæt den under Indstillinger → Websøgning.");
        }

        if (!Uri.TryCreate(connection.BaseUrl.Trim().TrimEnd('/') + "/", UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new SearXngException(HttpStatusCode.BadRequest, "Adressen skal være en http- eller https-adresse, fx http://server:8888.");
        }

        var client = httpClientFactory.CreateClient(HttpClientName);
        client.BaseAddress = uri;
        client.Timeout = TimeSpan.FromSeconds(Math.Max(1, connection.RequestTimeoutSeconds));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (!string.IsNullOrWhiteSpace(connection.ApiKey))
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", connection.ApiKey);
        }

        return client;
    }

    // Alle kald går herigennem, så netværksfejl og timeouts bliver til 502/504 (services.md regel 15).
    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpRequestMessage message, CancellationToken cancellationToken)
    {
        try
        {
            return await client.SendAsync(message, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new SearXngException(HttpStatusCode.BadGateway, $"Kunne ikke forbinde til SearXNG på {client.BaseAddress}: {ex.Message}");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new SearXngException(HttpStatusCode.GatewayTimeout,
                $"SearXNG på {client.BaseAddress} svarede ikke inden for {client.Timeout.TotalSeconds:0} sekunder. Timeout sættes under Indstillinger → Websøgning.");
        }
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
            throw new SearXngException(HttpStatusCode.BadGateway,
                $"Uventet svar fra SearXNG på {response.RequestMessage?.RequestUri?.AbsolutePath}: kunne ikke læses som {typeof(T).Name}. Er adressen en SearXNG-instans? {ex.Message}");
        }
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        var body = string.IsNullOrWhiteSpace(raw) ? $"SearXNG svarede {(int)response.StatusCode}." : raw.Trim();
        if (body.Length > 300)
        {
            body = body[..300] + " …";
        }

        var endpoint = response.RequestMessage?.RequestUri?.AbsolutePath;
        throw response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => new SearXngException(HttpStatusCode.BadGateway,
                $"SearXNG eller en proxy foran den afviste nøglen på {endpoint}. Ret feltet API-nøgle under Indstillinger → Websøgning.", response.StatusCode),
            HttpStatusCode.Forbidden => new SearXngException(HttpStatusCode.Forbidden,
                $"SearXNG afviste forespørgslen på {endpoint}. Slå JSON-formatet til i settings.yml (search.formats: [html, json]), og tjek, at limiteren ikke spærrer appens adresse.",
                response.StatusCode),
            HttpStatusCode.TooManyRequests => new SearXngException(HttpStatusCode.TooManyRequests,
                "SearXNG's limiter afviser for mange søgninger fra appen. Slå limiteren fra (server.limiter: false i settings.yml), eller undtag appens adresse.",
                response.StatusCode),
            _ => new SearXngException(response.StatusCode, body, response.StatusCode)
        };
    }
}
