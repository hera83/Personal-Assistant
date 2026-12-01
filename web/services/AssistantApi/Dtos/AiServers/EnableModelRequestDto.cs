namespace web.Services.AssistantApi.Dtos.AiServers;

public class EnableModelRequestDto
{
    public string ModelName { get; set; } = string.Empty;
    public List<string> Capabilities { get; set; } = [];
}
