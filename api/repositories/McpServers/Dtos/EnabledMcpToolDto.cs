namespace api.Repositories.McpServers.Dtos;

/// <summary>Et værktøj, assistenten må bruge: aktiveret, i serverens seneste liste og på en aktiv server.</summary>
public class EnabledMcpToolDto
{
    public Guid ToolId { get; set; }
    public Guid McpServerId { get; set; }
    public string ServerName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string Description { get; set; } = string.Empty;
    public string InputSchemaJson { get; set; } = string.Empty;
    public bool IsReadOnly { get; set; }
}
