namespace web.ViewModels.McpServers;

public class DeleteMcpServersViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string? Error { get; set; }
}
