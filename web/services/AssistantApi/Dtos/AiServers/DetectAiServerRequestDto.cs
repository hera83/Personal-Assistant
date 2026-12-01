namespace web.Services.AssistantApi.Dtos.AiServers;

public class DetectAiServerRequestDto
{
    public string BaseUrl { get; set; } = string.Empty;
    public string? ApiKey { get; set; }
}
