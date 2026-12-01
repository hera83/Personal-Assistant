namespace web.ViewModels.McpServers;

/// <summary>Fanen Værktøjer på en MCP-server: hvilke værktøjer assistenten må bruge, og hvilke der kun læser.</summary>
public class ToolsMcpServersViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public McpServerStatusViewModel Status { get; set; } = new();
    public List<McpToolItemViewModel> Tools { get; set; } = [];
    public string? Message { get; set; }
    public string? Error { get; set; }
}
