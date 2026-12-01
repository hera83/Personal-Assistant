namespace web.Services.AssistantApi.Dtos.AiServers;

public class UpdateEnabledModelRequestDto
{
    public bool UseServerCapabilities { get; set; }
    public List<string> Capabilities { get; set; } = [];
    public long? ManualVramBytes { get; set; }
    public long? ManualKvBytesPerToken { get; set; }
}
