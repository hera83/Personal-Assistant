using System.Net;
using System.Text.Json;
using api.Services.Mcp.Dtos.Common;
using api.Services.Mcp.Dtos.Tools;
using api.Services.Mcp.Interfaces;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace api.Services.Mcp;

/// <summary>
/// Klienten til eksterne MCP-servere over Streamable HTTP med SDK'et ModelContextProtocol.Core (light pattern uden egen HTTP-kode).
/// Forbindelsen gives med ved hvert kald (connections.md), og hvert kald åbner sin egen session, så der ikke holdes forbindelser åbne.
/// Den navngivne klient HttpClientName har kort connect-timeout og følger ikke redirects (connections.md regel 7 og 11). SDK'ets fejl
/// oversættes til McpException efter services.md regel 15.
/// </summary>
public class McpService(IHttpClientFactory httpClientFactory, ILoggerFactory loggerFactory) : IMcpService
{
    public const string HttpClientName = "Mcp";

    private static readonly Implementation ClientInfo = new() { Name = "personlig-assistent", Version = "1.0" };

    public Task<ListToolsResponseDto> ListToolsAsync(McpConnectionDto connection, CancellationToken cancellationToken = default) =>
        RunAsync(connection, async (client, token) =>
        {
            var tools = await client.ListToolsAsync(cancellationToken: token);
            return new ListToolsResponseDto
            {
                ServerName = client.ServerInfo?.Name,
                Version = client.ServerInfo?.Version,
                Tools = tools.Select(x => ToToolDto(x.ProtocolTool)).ToList()
            };
        }, cancellationToken);

    public Task<CallToolResponseDto> CallToolAsync(McpConnectionDto connection, string toolName, IReadOnlyDictionary<string, object?> arguments,
        CancellationToken cancellationToken = default) =>
        RunAsync(connection, async (client, token) =>
        {
            // SDK'et sender kun Mcp-Param-*-headerne, som nyere servere kan kræve, for værktøjer, det kender i sessionen. Uden listen skriver det
            // en advarsel i loggen ved hvert kald, og en server, der kræver headerne, afviser kaldet.
            await client.ListToolsAsync(cancellationToken: token);
            var result = await client.CallToolAsync(toolName, arguments, cancellationToken: token);
            return new CallToolResponseDto { IsError = result.IsError == true, Text = ToText(result) };
        }, cancellationToken);

    /// <summary>Opretter session, kører handlingen og lukker sessionen igen. Alle SDK'ets fejl oversættes her (services.md regel 15).</summary>
    private async Task<T> RunAsync<T>(McpConnectionDto connection, Func<McpClient, CancellationToken, Task<T>> action, CancellationToken cancellationToken)
    {
        var endpoint = Endpoint(connection);
        var seconds = Math.Max(1, connection.RequestTimeoutSeconds);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(seconds));

        var httpClient = httpClientFactory.CreateClient(HttpClientName);
        httpClient.Timeout = Timeout.InfiniteTimeSpan;
        var headers = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(connection.ApiKey))
        {
            headers["Authorization"] = "Bearer " + connection.ApiKey.Trim();
        }

        try
        {
            await using var transport = new HttpClientTransport(new HttpClientTransportOptions
            {
                Endpoint = endpoint,
                TransportMode = HttpTransportMode.StreamableHttp,
                AdditionalHeaders = headers,
                ConnectionTimeout = TimeSpan.FromSeconds(seconds)
            }, httpClient, loggerFactory, ownsHttpClient: true);
            await using var client = await McpClient.CreateAsync(transport,
                new McpClientOptions { ClientInfo = ClientInfo, InitializationTimeout = TimeSpan.FromSeconds(seconds) }, loggerFactory, timeout.Token);
            return await action(client, timeout.Token);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (Translate(ex, endpoint, seconds) is { } translated)
        {
            throw translated;
        }
    }

    /// <summary>Adressen skal være en hel http- eller https-adresse. Den er tjekket, da den blev gemt, men kontrolleres igen før kaldet.</summary>
    private static Uri Endpoint(McpConnectionDto connection)
    {
        if (string.IsNullOrWhiteSpace(connection.BaseUrl))
        {
            throw new McpException(HttpStatusCode.InternalServerError, "Adressen på MCP-serveren mangler. Sæt den under Indstillinger → MCP-servere.");
        }

        if (!Uri.TryCreate(connection.BaseUrl.Trim(), UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new McpException(HttpStatusCode.BadRequest, "Adressen skal være en http- eller https-adresse, fx http://homeassistant:8123/api/mcp.");
        }

        return uri;
    }

    /// <summary>
    /// SDK'ets og HttpClient's fejl som McpException. null for ukendte fejl, som går videre som programmeringsfejl (services.md regel 15).
    /// SDK'et kan pakke en HttpRequestException ind i sin egen exception, så hele kæden undersøges.
    /// </summary>
    private static McpException? Translate(Exception exception, Uri endpoint, int seconds)
    {
        if (exception is McpException ours)
        {
            return ours;
        }

        if (Find<HttpRequestException>(exception) is { } http)
        {
            return http.StatusCode switch
            {
                HttpStatusCode.Unauthorized => new McpException(HttpStatusCode.BadGateway,
                    $"MCP-serveren på {endpoint.Host} afviste tokenet. Ret feltet Token på serveren under Indstillinger → MCP-servere.", http.StatusCode),
                HttpStatusCode.Forbidden => new McpException(HttpStatusCode.Forbidden,
                    $"Tokenet har ikke adgang til MCP-serveren på {endpoint.Host}.", http.StatusCode),
                HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed => new McpException(HttpStatusCode.BadGateway,
                    $"Adressen {endpoint} svarer ikke som en MCP-server ({(int)http.StatusCode.Value}). Brug hele adressen på MCP-endpointet, fx http://homeassistant:8123/api/mcp.",
                    http.StatusCode),
                { } status => new McpException(HttpStatusCode.BadGateway, $"MCP-serveren på {endpoint.Host} svarede {(int)status}.", status),
                null => new McpException(HttpStatusCode.BadGateway, $"Kunne ikke forbinde til MCP-serveren på {endpoint.Host}:{endpoint.Port}: {http.Message}")
            };
        }

        if (exception is OperationCanceledException or TimeoutException || Find<TimeoutException>(exception) is not null)
        {
            return new McpException(HttpStatusCode.GatewayTimeout,
                $"MCP-serveren på {endpoint.Host} svarede ikke inden for {seconds} sekunder. Timeout sættes på serveren under Indstillinger → MCP-servere.");
        }

        return exception switch
        {
            ModelContextProtocol.McpProtocolException protocol => new McpException(HttpStatusCode.BadGateway,
                $"MCP-serveren på {endpoint.Host} svarede med en fejl: {protocol.Message}"),
            ModelContextProtocol.McpException mcp => new McpException(HttpStatusCode.BadGateway,
                $"Fejl i forbindelsen til MCP-serveren på {endpoint.Host}: {mcp.Message}"),
            JsonException json => new McpException(HttpStatusCode.BadGateway,
                $"Uventet svar fra MCP-serveren på {endpoint.Host}: {json.Message}"),
            _ => null
        };
    }

    private static T? Find<T>(Exception exception) where T : Exception
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is T found)
            {
                return found;
            }
        }

        return null;
    }

    private static ToolDto ToToolDto(Tool tool) => new()
    {
        Name = tool.Name,
        Title = tool.Title ?? tool.Annotations?.Title,
        Description = tool.Description ?? string.Empty,
        InputSchemaJson = tool.InputSchema.GetRawText(),
        ReadOnlyHint = tool.Annotations?.ReadOnlyHint == true
    };

    /// <summary>Tekst og tekst-ressourcer som de er. Andet indhold (billeder, lyd, links) beskrives kort, fordi modellen kun får tekst.</summary>
    private static string ToText(CallToolResult result)
    {
        var parts = new List<string>();
        foreach (var block in result.Content)
        {
            parts.Add(block switch
            {
                TextContentBlock text => text.Text,
                EmbeddedResourceBlock { Resource: TextResourceContents resource } => resource.Text,
                ResourceLinkBlock link => $"[Link: {link.Title ?? link.Name} {link.Uri}]",
                ImageContentBlock => "[Et billede fra værktøjet er udeladt.]",
                AudioContentBlock => "[Lyd fra værktøjet er udeladt.]",
                _ => $"[Indhold af typen {block.Type} er udeladt.]"
            });
        }

        if (parts.Count == 0 && result.StructuredContent is not null)
        {
            parts.Add(JsonSerializer.Serialize(result.StructuredContent));
        }

        return string.Join("\n\n", parts);
    }
}
