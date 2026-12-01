namespace web.Services.AssistantApi.Dtos.AiServers;

public class GpuDto
{
    public string Name { get; set; } = string.Empty;
    public long VramBytes { get; set; }
}
