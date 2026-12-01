using System.Collections.Concurrent;
using System.Net.WebSockets;

namespace api.Infrastructure.Realtime;

/// <summary>
/// Registeret over åbne forbindelser på realtidskanalen pr. bruger (singleton, step 17), så baggrundsjob kan sende til brugerens sider:
/// forslagene under mødet nu og notifikationerne i step 19. Kun RealtimeController melder forbindelser. Alle afsendelser går gennem
/// RealtimeChannel, som sender én besked ad gangen. En forbindelse, der er lukket, springes over.
/// </summary>
public sealed class RealtimeConnections
{
    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<RealtimeChannel, byte>> _byUser = new();

    /// <summary>Antallet af åbne forbindelser for brugeren.</summary>
    public int Count(Guid userId) => _byUser.TryGetValue(userId, out var channels) ? channels.Count : 0;

    /// <summary>Melder en forbindelse. Den er væk igen, når det, der returneres, bliver disposed.</summary>
    public IDisposable Register(Guid userId, RealtimeChannel channel)
    {
        _byUser.GetOrAdd(userId, _ => new ConcurrentDictionary<RealtimeChannel, byte>())[channel] = 0;
        return new Registration(this, userId, channel);
    }

    /// <summary>Sender beskeden til alle brugerens åbne forbindelser. Giver antallet, den nåede frem til. Kaster ikke for en forbindelse, der lukker.</summary>
    public async Task<int> SendToUserAsync(Guid userId, object message, CancellationToken cancellationToken)
    {
        if (!_byUser.TryGetValue(userId, out var channels))
        {
            return 0;
        }

        var sent = 0;
        foreach (var channel in channels.Keys)
        {
            if (channel.State != WebSocketState.Open)
            {
                continue;
            }

            try
            {
                await channel.SendJsonAsync(message, cancellationToken);
                sent++;
            }
            catch (Exception ex) when (ex is WebSocketException or ObjectDisposedException or IOException)
            {
                // Forbindelsen lukkede imens. Den melder sig selv ud.
            }
        }

        return sent;
    }

    private sealed class Registration(RealtimeConnections owner, Guid userId, RealtimeChannel channel) : IDisposable
    {
        private int _removed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _removed, 1) == 0 && owner._byUser.TryGetValue(userId, out var channels))
            {
                channels.TryRemove(channel, out _);
            }
        }
    }
}
