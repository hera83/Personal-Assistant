namespace web.Services.AssistantApi.Dtos.McpServers;

/// <summary>En MCP-server fra api. Aldrig tokenet, kun om der er et.</summary>
public class McpServerDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public bool HasApiKey { get; set; }
    public int RequestTimeoutSeconds { get; set; }
    public bool IsActive { get; set; }

    /// <summary>Unknown, Ok eller Error.</summary>
    public string LastStatus { get; set; } = string.Empty;

    public string? LastStatusMessage { get; set; }
    public DateTime? LastCheckedAt { get; set; }
    public string? ServerName { get; set; }
    public string? Version { get; set; }
    public int ToolCount { get; set; }
    public int EnabledToolCount { get; set; }
    public DateTime UpdatedAt { get; set; }
}
