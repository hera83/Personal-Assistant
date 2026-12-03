using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace api.Infrastructure.Realtime;

/// <summary>
/// Hvornår en systembesked med værktøjer sidst blev sendt til en server (PrimeAsync, step 51), så en side, der åbnes igen lige efter, ikke sender den
/// igen. Serveren husker begyndelsen af prompten (Ollamas cache), så den næste gang kun regner på det nye, men api kan ikke spørge, om
/// den stadig gør det. Derfor er det en tidsgrænse (Conversations:PrimeReuseSeconds): inden for den antages cachen at være intakt. Har et andet kald
/// til samme model skrevet over den, tager første svar længere tid, som før opvarmningen blev lavet (step 24). Singleton og kun i hukommelsen.
/// </summary>
public class PromptPrimeCache(TimeProvider timeProvider)
{
    /// <summary>Gamle poster ryddes, når der er så mange, så hukommelsen ikke vokser.</summary>
    private const int PruneAbove = 200;

    private static readonly TimeSpan MaxAge = TimeSpan.FromHours(1);

    private readonly ConcurrentDictionary<string, DateTimeOffset> _primed = new();

    /// <summary>
    /// Fingeraftrykket af det, serveren får: bruger, model på serveren, kontekstvindue, om svaret læses op eller gives i et møde, og systembeskeden
    /// og værktøjerne. Ændres noget af det, er det en ny prompt, og serveren skal regne på den.
    /// </summary>
    public static string Key(Guid userId, Guid serverModelId, int? contextLength, bool spoken, bool meeting, string systemPrompt, string toolsJson)
    {
        var text = $"{userId:N}|{serverModelId:N}|{contextLength}|{spoken}|{meeting}|{systemPrompt}|{toolsJson}";
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }

    /// <summary>Er den sendt inden for window? Med et vindue på 0 er svaret altid nej.</summary>
    public bool WasPrimedWithin(string key, TimeSpan window) =>
        window > TimeSpan.Zero && _primed.TryGetValue(key, out var at) && timeProvider.GetUtcNow() - at < window;

    /// <summary>Systembeskeden er sendt til serveren nu.</summary>
    public void Remember(string key)
    {
        var now = timeProvider.GetUtcNow();
        _primed[key] = now;
        if (_primed.Count <= PruneAbove)
        {
            return;
        }

        foreach (var (oldKey, at) in _primed)
        {
            if (now - at > MaxAge)
            {
                _primed.TryRemove(oldKey, out _);
            }
        }
    }
}
