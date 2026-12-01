namespace web.Services.AssistantApi.Dtos.McpServers;

public class UpdateMcpServerRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Keep, Replace (med NewApiKey) eller Clear.</summary>
    public string ApiKeyChange { get; set; } = "Keep";

    public string? NewApiKey { get; set; }
    public int RequestTimeoutSeconds { get; set; } = 30;
    public bool IsActive { get; set; } = true;
}
