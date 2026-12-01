using api.Infrastructure.AiAdapters;

namespace api.Repositories.AiServers.Dtos;

/// <summary>Den dekrypterede forbindelse til en AI-server. Gives kun videre til adapteren og må aldrig logges eller sendes ud (connections.md regel 4).</summary>
public class AiServerConnectionDto
{
    /// <summary>Det, serveren kan ifølge seneste vellykkede Test forbindelse. null: alt, servertypen kan.</summary>
    public AiServerCapabilities? DetectedCapabilities { get; set; }

    public Guid Id { get; set; }
    public string ServerType { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string? ApiKey { get; set; }
    public int RequestTimeoutSeconds { get; set; }
    public bool IsActive { get; set; }
    public bool AllowModelManagement { get; set; }
}
