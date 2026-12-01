namespace web.Services.AssistantApi.Dtos.AiServers;

public class CreateAiServerRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string ServerType { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string? ApiKey { get; set; }
    public int RequestTimeoutSeconds { get; set; } = 120;
    public bool IsActive { get; set; } = true;
    public bool AllowModelManagement { get; set; }
}
