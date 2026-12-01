namespace web.ViewModels.AiServers;

public class AiServerListItemViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TypeDisplayName { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool AllowModelManagement { get; set; }
    public ServerStatusViewModel Status { get; set; } = new();
}
