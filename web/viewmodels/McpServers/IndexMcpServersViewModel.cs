namespace web.ViewModels.McpServers;

/// <summary>Fanen MCP-servere: serverne med status og værktøjer.</summary>
public class IndexMcpServersViewModel
{
    public List<McpServerListItemViewModel> Servers { get; set; } = [];
    public string? Message { get; set; }
    public string? Error { get; set; }
}
