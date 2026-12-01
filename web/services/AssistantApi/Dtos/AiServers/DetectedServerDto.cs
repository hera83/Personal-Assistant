namespace web.Services.AssistantApi.Dtos.AiServers;

public class DetectedServerDto
{
    public string ServerType { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string? Version { get; set; }
    public int? ModelCount { get; set; }
}
