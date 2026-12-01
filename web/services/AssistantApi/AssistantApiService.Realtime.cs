using System.Net;
using System.Net.WebSockets;

namespace web.Services.AssistantApi;

public partial class AssistantApiService
{
    public async Task<WebSocket> ConnectRealtimeAsync(CancellationToken cancellationToken = default)
    {
        var settings = await configurationProvider.GetActiveConfigurationAsync(cancellationToken);
        var (socket, uri) = httpClientFactory.CreateWebSocket(settings, "Realtime/Connect");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(settings.RequestTimeoutSeconds));
        try
        {
            await socket.ConnectAsync(uri, timeout.Token);
            return socket;
        }
        catch (WebSocketException ex)
        {
            var status = socket.HttpStatusCode;
            socket.Dispose();
            throw status switch
            {
                HttpStatusCode.Unauthorized => new AssistantApiException(HttpStatusCode.BadGateway,
                    "api afviste appens nøgle på Realtime/Connect (AssistantApi:ApiKey mangler, er ugyldig eller udløbet).", status),
                HttpStatusCode.Forbidden => new AssistantApiException(HttpStatusCode.Forbidden,
                    "api afviste realtidsforbindelsen: nøglen i AssistantApi:ApiKey må ikke handle på vegne af brugere, eller brugeren mangler.", status),
                default(HttpStatusCode) => new AssistantApiException(HttpStatusCode.BadGateway,
                    $"Kunne ikke forbinde til api ({uri.GetLeftPart(UriPartial.Authority)}): {ex.Message}"),
                _ => new AssistantApiException(status, $"api afviste realtidsforbindelsen med {(int)status}.", status)
            };
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            socket.Dispose();
            throw new AssistantApiException(HttpStatusCode.GatewayTimeout,
                $"api svarede ikke inden for {settings.RequestTimeoutSeconds} sekunder. Timeout styres af AssistantApi:RequestTimeoutSeconds.");
        }
    }
}
