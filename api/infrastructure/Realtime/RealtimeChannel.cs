using System.Net.WebSockets;
using System.Text.Json;

namespace api.Infrastructure.Realtime;

/// <summary>
/// En WebSocket på realtidskanalen: læser hele beskeder med en grænse for størrelsen og sender JSON.
/// Et svar, der streames, og beskedløkken sender på samme forbindelse, men en WebSocket tillader kun én afsendelse ad gangen.
/// Derfor går alle afsendelser gennem en lås.
/// </summary>
public sealed class RealtimeChannel(WebSocket socket, int maxMessageBytes) : IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim _sendLock = new(1, 1);

    public WebSocketState State => socket.State;

    public Task SendJsonAsync(object message, CancellationToken cancellationToken) =>
        SendAsync(JsonSerializer.SerializeToUtf8Bytes(message, message.GetType(), Json), WebSocketMessageType.Text, cancellationToken);

    public async Task SendAsync(ReadOnlyMemory<byte> payload, WebSocketMessageType type, CancellationToken cancellationToken)
    {
        await _sendLock.WaitAsync(cancellationToken);
        try
        {
            await socket.SendAsync(payload, type, true, cancellationToken);
        }
        finally
        {
            _sendLock.Release();
        }
    }

    /// <summary>Lukker forbindelsen fra serverens side. Er klienten allerede væk, er der intet at lukke, og det er ingen fejl.</summary>
    public async Task CloseOutputAsync(WebSocketCloseStatus status, string? description)
    {
        await _sendLock.WaitAsync();
        try
        {
            await socket.CloseOutputAsync(status, description, CancellationToken.None);
        }
        catch (Exception ex) when (ex is WebSocketException or IOException or ObjectDisposedException)
        {
            // Klienten lukkede og forsvandt, før svaret på lukningen nåede frem.
        }
        finally
        {
            _sendLock.Release();
        }
    }

    /// <summary>Læser én hel besked (alle fragmenter). Returnerer null som payload, hvis den er større end grænsen.</summary>
    public async Task<(WebSocketMessageType Type, byte[]? Payload)> ReceiveAsync(CancellationToken cancellationToken)
    {
        var buffer = new byte[16 * 1024];
        using var message = new MemoryStream();
        WebSocketReceiveResult result;
        do
        {
            result = await socket.ReceiveAsync(buffer, cancellationToken);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                return (WebSocketMessageType.Close, []);
            }

            if (message.Length + result.Count > maxMessageBytes)
            {
                return (result.MessageType, null);
            }

            message.Write(buffer, 0, result.Count);
        } while (!result.EndOfMessage);

        return (result.MessageType, message.ToArray());
    }

    public void Dispose() => _sendLock.Dispose();
}
