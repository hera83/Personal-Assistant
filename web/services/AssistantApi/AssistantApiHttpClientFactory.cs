using System.Net;
using System.Net.WebSockets;
using web.Infrastructure.Authentication;

namespace web.Services.AssistantApi;

/// <summary>
/// Laver klienter til api: adresse, timeout, x-api-key og den indloggede brugers x-user-id og x-user-role.
/// </summary>
public class AssistantApiHttpClientFactory(IHttpClientFactory httpClientFactory, CurrentUser currentUser)
{
    public const string ClientName = "AssistantApi";

    public HttpClient Create(AssistantApiSettings settings)
    {
        var baseAddress = BaseAddress(settings);
        var client = httpClientFactory.CreateClient(ClientName);
        client.BaseAddress = baseAddress;
        client.Timeout = TimeSpan.FromSeconds(settings.RequestTimeoutSeconds);
        foreach (var (name, value) in Headers(settings))
        {
            client.DefaultRequestHeaders.Add(name, value);
        }

        return client;
    }

    /// <summary>En WebSocket-klient med de samme headere. Adressen er api's realtidsendpoint med ws:// eller wss://.</summary>
    public (ClientWebSocket Socket, Uri Uri) CreateWebSocket(AssistantApiSettings settings, string path)
    {
        var baseAddress = BaseAddress(settings);
        var builder = new UriBuilder(new Uri(baseAddress, path)) { Scheme = baseAddress.Scheme == Uri.UriSchemeHttps ? "wss" : "ws" };
        var socket = new ClientWebSocket();
        socket.Options.CollectHttpResponseDetails = true;
        socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(30);
        foreach (var (name, value) in Headers(settings))
        {
            socket.Options.SetRequestHeader(name, value);
        }

        return (socket, builder.Uri);
    }

    private static Uri BaseAddress(AssistantApiSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.BaseUrl))
        {
            throw new AssistantApiException(HttpStatusCode.InternalServerError, "AssistantApi:BaseUrl er ikke sat.");
        }

        return new Uri(settings.BaseUrl.TrimEnd('/') + "/", UriKind.Absolute);
    }

    private IEnumerable<(string Name, string Value)> Headers(AssistantApiSettings settings)
    {
        if (!string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            yield return ("x-api-key", settings.ApiKey);
        }

        if (currentUser.Id is { } userId)
        {
            yield return ("x-user-id", userId.ToString());
            yield return ("x-user-role", currentUser.IsAdmin ? "Admin" : "User");
        }
    }
}
