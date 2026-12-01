namespace web.Services.AssistantApi.Dtos.AiServers;

public class UpdateAiServerRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string ServerType { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public int RequestTimeoutSeconds { get; set; } = 120;
    public bool IsActive { get; set; } = true;
    public bool AllowModelManagement { get; set; }

    /// <summary>Keep, Replace eller Clear.</summary>
    public string ApiKeyChange { get; set; } = "Keep";

    public string? NewApiKey { get; set; }
}
