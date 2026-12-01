namespace api.Repositories.McpServers.Dtos;

/// <summary>Et værktøj, som serveren meldte det i sin liste. Bruges til at opdatere serverens værktøjer (SyncToolsAsync).</summary>
public class McpToolDefinitionDto
{
    public string Name { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string Description { get; set; } = string.Empty;
    public string InputSchemaJson { get; set; } = "{\"type\":\"object\"}";
    public bool ReadOnlyHint { get; set; }
}
