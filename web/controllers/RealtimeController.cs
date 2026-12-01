using System.Net.WebSockets;
using web.Services.AssistantApi.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace web.Controllers;

/// <summary>
/// Relayet for realtidskanalen: browseren taler kun med web, og web videresender til api's Realtime/Connect
/// på vegne af den indloggede bruger. Kræver login, og et fremmed Origin afvises (cross-site WebSocket hijacking).
/// </summary>
public class RealtimeController(IAssistantApiService assistantApi, IWebHostEnvironment environment) : Controller
{
    private const int BufferSize = 16 * 1024;

    [HttpGet]
    public async Task Connect(CancellationToken cancellationToken)
    {
        if (!HttpContext.WebSockets.IsWebSocketRequest)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        if (!IsSameOrigin())
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        // Forbindelsen til api åbnes, før browserens accepteres. Fejler den, svarer GlobalExceptionHandler med 502/504.
        using var upstream = await assistantApi.ConnectRealtimeAsync(cancellationToken);
        using var browser = await HttpContext.WebSockets.AcceptWebSocketAsync();
        using var relay = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        var toApi = PumpAsync(browser, upstream, relay.Token);
        var toBrowser = PumpAsync(upstream, browser, relay.Token);
        var first = await Task.WhenAny(toApi, toBrowser);

        // Lukkede den ene side pænt, så får den anden retning tid til at afslutte lukningen (close-handshake).
        // Forsvandt den brat, stoppes den anden retning med det samme.
        if (first.IsCompletedSuccessfully)
        {
            await Task.WhenAny(first == toApi ? toBrowser : toApi, Task.Delay(TimeSpan.FromSeconds(5), CancellationToken.None));
        }

        relay.Cancel();
        await Task.WhenAll(Quietly(toApi), Quietly(toBrowser));

        if (browser.State is WebSocketState.Open or WebSocketState.CloseReceived)
        {
            await Quietly(browser.CloseOutputAsync(WebSocketCloseStatus.EndpointUnavailable, "Forbindelsen til serveren blev afbrudt.", CancellationToken.None));
        }
    }

    /// <summary>Testside til realtidskanalen. Findes kun i Development.</summary>
    [HttpGet]
    public IActionResult Test() => environment.IsDevelopment() ? View() : NotFound();

    private bool IsSameOrigin()
    {
        var origin = Request.Headers.Origin.ToString();
        return Uri.TryCreate(origin, UriKind.Absolute, out var uri)
            && string.Equals(uri.Authority, Request.Host.Value, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Videresender beskeder én vej, til den ene side lukker. Lukningen sendes videre til den anden side.</summary>
    private static async Task PumpAsync(WebSocket from, WebSocket to, CancellationToken cancellationToken)
    {
        var buffer = new byte[BufferSize];
        while (true)
        {
            var result = await from.ReceiveAsync(buffer, cancellationToken);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                if (to.State is WebSocketState.Open or WebSocketState.CloseReceived)
                {
                    await to.CloseOutputAsync(result.CloseStatus ?? WebSocketCloseStatus.NormalClosure, result.CloseStatusDescription, CancellationToken.None);
                }

                return;
            }

            await to.SendAsync(buffer.AsMemory(0, result.Count), result.MessageType, result.EndOfMessage, cancellationToken);
        }
    }

    // Bevidst afvigelse (web/.claude/CLAUDE.md): når den ene side lukker eller forsvinder, stoppes den anden retning.
    // Det er en normal afslutning af forbindelsen og ikke en fejl, der skal vises eller logges.
    private static async Task Quietly(Task pump)
    {
        try
        {
            await pump;
        }
        catch (Exception ex) when (ex is OperationCanceledException or WebSocketException)
        {
        }
    }
}
