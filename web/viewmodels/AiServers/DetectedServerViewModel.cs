namespace web.ViewModels.AiServers;

public class DetectedServerViewModel
{
    public string ServerType { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string? Version { get; set; }
    public int? ModelCount { get; set; }
}
