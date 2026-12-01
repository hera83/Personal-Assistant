using System.Collections.Concurrent;

namespace api.Infrastructure.Authentication;

/// <summary>
/// Hvilke brugere api har set i dag med hvilken rolle (singleton, step 19), så ApiKeyAuthenticationHandler kun skriver i KnownUsers, når en
/// bruger er ny, har skiftet rolle eller ikke er set i dag. KnownUsers er de administratorer, notifikationer til alle administratorer går til.
/// </summary>
public sealed class KnownUserCache
{
    private readonly ConcurrentDictionary<Guid, (bool IsAdmin, DateOnly Day)> _seen = new();

    public bool NeedsRecord(Guid userId, bool isAdmin, DateOnly today) =>
        !_seen.TryGetValue(userId, out var seen) || seen.IsAdmin != isAdmin || seen.Day != today;

    public void Remember(Guid userId, bool isAdmin, DateOnly today) => _seen[userId] = (isAdmin, today);
}
