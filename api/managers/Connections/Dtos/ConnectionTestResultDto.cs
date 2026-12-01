using api.Infrastructure.AiAdapters;

namespace api.Managers.Connections.Dtos;

/// <summary>Resultatet af Test forbindelse eller statustjekket for én forbindelse.</summary>
public class ConnectionTestResultDto
{
    public bool Ok { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Version { get; set; }
    public int? ModelCount { get; set; }

    /// <summary>Det, serveren kan, når det afhænger af versionen eller opstarten. null: alt, servertypen kan.</summary>
    public AiServerCapabilities? Capabilities { get; set; }

    public DateTime CheckedAt { get; set; }
}
