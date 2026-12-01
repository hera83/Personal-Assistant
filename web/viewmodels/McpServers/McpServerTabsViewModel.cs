namespace web.ViewModels.McpServers;

/// <summary>Fanerne Værktøjer og Server på en MCP-server.</summary>
public class McpServerTabsViewModel
{
    public Guid ServerId { get; set; }

    /// <summary>Tools eller Edit.</summary>
    public string Active { get; set; } = string.Empty;
}
