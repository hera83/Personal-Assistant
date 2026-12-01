namespace api.Dtos.McpServers;

/// <summary>En MCP-server i svarene. Indeholder aldrig tokenet, kun om der er et.</summary>
public class McpServerItemDto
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

    /// <summary>Navnet og versionen, serveren selv oplyser.</summary>
    public string? ServerName { get; set; }

    public string? Version { get; set; }

    /// <summary>Værktøjerne i serverens seneste liste og de aktiverede af dem.</summary>
    public int ToolCount { get; set; }

    public int EnabledToolCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
