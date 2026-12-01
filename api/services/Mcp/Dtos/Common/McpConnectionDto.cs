namespace api.Services.Mcp.Dtos.Common;

/// <summary>Forbindelsen til en MCP-server, som gives med ved hvert kald (connections.md). Tokenet må aldrig logges.</summary>
public sealed class McpConnectionDto
{
    /// <summary>Hele adressen på MCP-endpointet, fx http://homeassistant:8123/api/mcp.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Sendes som "Authorization: Bearer". Null uden token.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Gælder hele kaldet: forbindelse, initialisering og selve kaldet.</summary>
    public int RequestTimeoutSeconds { get; set; } = 30;
}
