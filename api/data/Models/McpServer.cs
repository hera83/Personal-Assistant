namespace api.Data.Models;

/// <summary>
/// En ekstern MCP-server (Model Context Protocol) over Streamable HTTP, som en administrator tilmelder under Indstillinger → MCP-servere
/// (connections.md). Værktøjerne fra serveren ligger i McpServerTools og ejes af serveren.
/// </summary>
public class McpServer : EntityBase
{
    /// <summary>Navnet, brugerne ser ved serverens værktøjer, fx "Home Assistant".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Hele adressen på serverens MCP-endpoint, fx http://homeassistant:8123/api/mcp.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Token, der sendes som Authorization: Bearer, krypteret med Connections:EncryptionKey. Null uden token.</summary>
    public string? EncryptedApiKey { get; set; }

    public int RequestTimeoutSeconds { get; set; } = 30;

    public bool IsActive { get; set; } = true;

    public ConnectionStatus LastStatus { get; set; } = ConnectionStatus.Unknown;

    public string? LastStatusMessage { get; set; }

    public DateTime? LastCheckedAt { get; set; }

    /// <summary>Navnet, serveren selv oplyser (serverInfo.name).</summary>
    public string? ServerName { get; set; }

    /// <summary>Versionen, serveren selv oplyser (serverInfo.version).</summary>
    public string? Version { get; set; }

    public List<McpServerTool> Tools { get; set; } = [];
}
