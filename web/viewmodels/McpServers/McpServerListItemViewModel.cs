namespace web.ViewModels.McpServers;

public class McpServerListItemViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public McpServerStatusViewModel Status { get; set; } = new();

    /// <summary>Fx "2 af 6 aktiveret".</summary>
    public string ToolsText { get; set; } = string.Empty;
}
