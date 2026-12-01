using api.Data.Models;
using api.Infrastructure.AiAdapters;

namespace api.Repositories.ModelRoles.Dtos;

/// <summary>
/// Rollevalget: alt, der skal til for at kalde rollens model. Indeholder serverens dekrypterede nøgle og må aldrig logges
/// eller sendes ud (connections.md regel 4). Adapteren hentes fra AiAdapterFactory med ServerType.
/// </summary>
public class ModelRoleSelectionDto
{
    public string Role { get; set; } = string.Empty;
    public Guid AiServerId { get; set; }
    public string ServerType { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string? ApiKey { get; set; }
    public int RequestTimeoutSeconds { get; set; }
    public bool ServerIsActive { get; set; }

    /// <summary>Det, serveren kan ifølge seneste Test forbindelse (null: alt, servertypen kan). Brug adapter.CapabilitiesFor(ServerCapabilities).</summary>
    public AiServerCapabilities? ServerCapabilities { get; set; }
    public Guid AiServerModelId { get; set; }
    public string ModelName { get; set; } = string.Empty;
    public int ContextLength { get; set; }
    public string? KeepAlive { get; set; }

    /// <summary>Serverens seneste status fra Test forbindelse og statusjobbet (step 25: embeddings til søgning springes over, når den er Error).</summary>
    public ConnectionStatus ServerStatus { get; set; }
}
