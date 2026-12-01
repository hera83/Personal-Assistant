using System.Net;
using System.Text.Json;
using web.Services.AssistantApi.Dtos.Assistant;
using web.Services.AssistantApi.Dtos.Common;

namespace web.Services.AssistantApi;

public partial class AssistantApiService
{
    /// <summary>
    /// Statustjekket bag feltet i sidebaren og siden Assistent: GET Assistant/GetStatus med appens nøgle og brugerens kontekst.
    /// Svaret har også assistentens status (rollen Samtale og serveren bag den).
    /// "Ingen forbindelse" er et forventet udfald her, så metoden kaster ikke ved forbindelsesfejl (web/.claude/CLAUDE.md).
    /// </summary>
    public async Task<ApiStatusDto> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var settings = await configurationProvider.GetActiveConfigurationAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(settings.BaseUrl) || string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            return new ApiStatusDto { State = ApiConnectionState.NotConfigured, Detail = "AssistantApi:BaseUrl eller AssistantApi:ApiKey er ikke sat." };
        }

        using var client = httpClientFactory.Create(settings);
        client.Timeout = TimeSpan.FromSeconds(Math.Min(settings.RequestTimeoutSeconds, 10));
        try
        {
            using var response = await client.GetAsync("Assistant/GetStatus", cancellationToken);
            return response.StatusCode switch
            {
                HttpStatusCode.OK => new ApiStatusDto
                {
                    State = ApiConnectionState.Connected,
                    Detail = "Forbundet.",
                    Assistant = await ReadAssistantStatusAsync(response, cancellationToken)
                },
                HttpStatusCode.Unauthorized => new ApiStatusDto { State = ApiConnectionState.KeyRejected, Detail = "api afviser nøglen i AssistantApi:ApiKey." },
                HttpStatusCode.Forbidden => new ApiStatusDto { State = ApiConnectionState.KeyLacksPermission, Detail = "Nøglen i AssistantApi:ApiKey må ikke handle på vegne af brugere." },
                _ => new ApiStatusDto { State = ApiConnectionState.Error, Detail = $"api svarede {(int)response.StatusCode}." }
            };
        }
        catch (HttpRequestException ex)
        {
            return new ApiStatusDto { State = ApiConnectionState.Unreachable, Detail = $"Kan ikke nå api på {client.BaseAddress}: {ex.Message}" };
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new ApiStatusDto { State = ApiConnectionState.Unreachable, Detail = $"api svarede ikke inden for {client.Timeout.TotalSeconds:0} sekunder." };
        }
    }

    /// <summary>Et svar, der ikke kan læses, giver ingen assistentstatus. Statustjekket kaster ikke.</summary>
    private static async Task<AssistantStatusDto?> ReadAssistantStatusAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return JsonSerializer.Deserialize<AssistantStatusDto>(await response.Content.ReadAsStringAsync(cancellationToken), JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
