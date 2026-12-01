namespace web.Services.AssistantApi.Dtos.AiServers;

public class DetectAiServerResponseDto
{
    public List<DetectedServerDto> Suggestions { get; set; } = [];
}
