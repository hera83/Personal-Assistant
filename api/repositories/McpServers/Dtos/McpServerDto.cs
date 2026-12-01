using api.Data.Models;

namespace api.Repositories.McpServers.Dtos;

/// <summary>En MCP-server uden token, kun om der er et (connections.md regel 3).</summary>
public class McpServerDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public bool HasApiKey { get; set; }
    public int RequestTimeoutSeconds { get; set; }
    public bool IsActive { get; set; }
    public ConnectionStatus LastStatus { get; set; }
    public string? LastStatusMessage { get; set; }
    public DateTime? LastCheckedAt { get; set; }
    public string? ServerName { get; set; }
    public string? Version { get; set; }

    /// <summary>Værktøjerne fra serverens seneste liste.</summary>
    public int ToolCount { get; set; }

    /// <summary>Værktøjer, der er aktiveret og findes på serveren.</summary>
    public int EnabledToolCount { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
