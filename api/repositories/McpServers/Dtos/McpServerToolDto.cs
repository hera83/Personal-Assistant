namespace api.Repositories.McpServers.Dtos;

/// <summary>Et værktøj på en MCP-server med administratorens valg.</summary>
public class McpServerToolDto
{
    public Guid Id { get; set; }
    public Guid McpServerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string Description { get; set; } = string.Empty;
    public string InputSchemaJson { get; set; } = string.Empty;
    public bool ReadOnlyHint { get; set; }
    public bool IsEnabled { get; set; }
    public bool IsReadOnly { get; set; }
    public bool IsAvailable { get; set; }
    public bool ChangedByServer { get; set; }
    public DateTime UpdatedAt { get; set; }
}
