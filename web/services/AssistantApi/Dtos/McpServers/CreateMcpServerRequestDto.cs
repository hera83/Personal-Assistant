namespace web.Services.AssistantApi.Dtos.McpServers;

public class CreateMcpServerRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string? ApiKey { get; set; }
    public int RequestTimeoutSeconds { get; set; } = 30;
    public bool IsActive { get; set; } = true;
}
