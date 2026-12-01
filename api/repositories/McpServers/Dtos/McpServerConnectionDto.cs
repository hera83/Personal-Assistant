namespace api.Repositories.McpServers.Dtos;

/// <summary>Den dekrypterede forbindelse til en MCP-server (connections.md regel 4). Må aldrig logges eller sendes ud.</summary>
public class McpServerConnectionDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string? ApiKey { get; set; }
    public int RequestTimeoutSeconds { get; set; }
    public bool IsActive { get; set; }
}
