using System.Net;

namespace api.Infrastructure.AiAdapters;

/// <summary>Vælger adapter ud fra servertypen (aiservers.md regel 5). Bruger ingen repositories.</summary>
public class AiAdapterFactory(IEnumerable<IAiServerAdapter> adapters)
{
    /// <summary>Den navngivne HttpClient til AI-servere: kort connect-timeout og ingen redirects (aiservers.md regel 13).</summary>
    public const string HttpClientName = "AiServers";

    private readonly List<IAiServerAdapter> _adapters = adapters.ToList();

    public IReadOnlyList<IAiServerAdapter> All => _adapters;

    public IAiServerAdapter Get(string serverType) =>
        Find(serverType) ?? throw new AiServerException(HttpStatusCode.BadRequest, $"Ukendt servertype: {serverType}.");

    /// <summary>Adapteren til servertypen, eller null, hvis der ikke findes en.</summary>
    public IAiServerAdapter? Find(string serverType) =>
        _adapters.FirstOrDefault(x => string.Equals(x.ServerType, serverType, StringComparison.OrdinalIgnoreCase));

    public bool IsKnown(string serverType) => Find(serverType) is not null;
}
