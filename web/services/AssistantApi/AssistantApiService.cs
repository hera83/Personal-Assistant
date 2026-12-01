using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Errors;
using web.Services.AssistantApi.Interfaces;

namespace web.Services.AssistantApi;

/// <summary>
/// Klienten til appens eget api. Følger services.md med én bevidst afvigelse (web/.claude/CLAUDE.md):
/// 400, 403, 404 og 409 er forventede udfald, som returneres som ApiResult, så controllerne kan vise dem. Det samme gælder
/// 502 og 504 med ProblemDetails fra api, som betyder, at et system bag api (fx en AI-server) ikke svarer.
/// Kun manglende konfiguration, forbindelsesfejl, timeout, en afvist nøgle (401) og andre 5xx bliver til AssistantApiException.
/// </summary>
public partial class AssistantApiService(
    IAssistantApiConfigurationProvider configurationProvider,
    AssistantApiHttpClientFactory httpClientFactory) : IAssistantApiService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private async Task<HttpClient> CreateClientAsync(CancellationToken cancellationToken)
    {
        var settings = await configurationProvider.GetActiveConfigurationAsync(cancellationToken);
        return httpClientFactory.Create(settings);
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
            throw new AssistantApiException(HttpStatusCode.BadGateway, $"Kunne ikke forbinde til api ({client.BaseAddress}): {ex.Message}");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new AssistantApiException(HttpStatusCode.GatewayTimeout,
                $"api svarede ikke inden for {client.Timeout.TotalSeconds:0} sekunder. Timeout styres af AssistantApi:RequestTimeoutSeconds.");
        }
    }

    /// <summary>
    /// 2xx giver Success med værdien, 400/403/404/409 giver det forventede udfald, 502/504 med ProblemDetails giver Unavailable,
    /// og alt andet kaster AssistantApiException.
    /// </summary>
    private static async Task<ApiResult<T>> ToResultAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            var hasBody = response.StatusCode != HttpStatusCode.NoContent && response.Content.Headers.ContentLength != 0;
            return new ApiResult<T> { Outcome = ApiOutcome.Success, Value = hasBody ? await ReadJsonAsync<T>(response, cancellationToken) : default };
        }

        var (error, raw) = await ReadErrorAsync(response, cancellationToken);
        ApiOutcome? outcome = response.StatusCode switch
        {
            HttpStatusCode.BadRequest => ApiOutcome.BadRequest,
            HttpStatusCode.Forbidden => ApiOutcome.Forbidden,
            HttpStatusCode.NotFound => ApiOutcome.NotFound,
            HttpStatusCode.Conflict => ApiOutcome.Conflict,
            // api svarede selv med ProblemDetails: det er systemet bag api, der ikke svarer, ikke api.
            HttpStatusCode.BadGateway or HttpStatusCode.GatewayTimeout when IsProblemDetails(response) => ApiOutcome.Unavailable,
            _ => null
        };

        var message = error?.Detail ?? error?.Title ?? (string.IsNullOrWhiteSpace(raw) ? $"api svarede {(int)response.StatusCode}." : raw);
        if (outcome is null)
        {
            var endpoint = response.RequestMessage?.RequestUri?.AbsolutePath;
            throw response.StatusCode == HttpStatusCode.Unauthorized
                ? new AssistantApiException(HttpStatusCode.BadGateway,
                    $"api afviste appens nøgle på {endpoint} (AssistantApi:ApiKey mangler, er ugyldig eller udløbet). Svar: {message}", response.StatusCode)
                : new AssistantApiException(response.StatusCode, message, response.StatusCode);
        }

        return new ApiResult<T> { Outcome = outcome.Value, Errors = error?.Errors ?? [], Message = message };
    }

    private static bool IsProblemDetails(HttpResponseMessage response) =>
        response.Content.Headers.ContentType?.MediaType == "application/problem+json";

    private static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        try
        {
            return JsonSerializer.Deserialize<T>(payload, JsonOptions) ?? throw new JsonException("Svaret var tomt.");
        }
        catch (JsonException ex)
        {
            throw new AssistantApiException(HttpStatusCode.BadGateway,
                $"Uventet svar fra api på {response.RequestMessage?.RequestUri?.AbsolutePath}: kunne ikke læses som {typeof(T).Name}. {ex.Message}");
        }
    }

    private static async Task<(ErrorResponseDto? Error, string Raw)> ReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        try
        {
            return (JsonSerializer.Deserialize<ErrorResponseDto>(raw, JsonOptions), raw);
        }
        catch (JsonException)
        {
            // Body'en er ikke ProblemDetails. Brug den rå tekst.
            return (null, raw);
        }
    }
}
