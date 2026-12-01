namespace web.Services.AssistantApi.Dtos.AiServers;

/// <summary>En AI-server fra api. Indeholder aldrig API-nøglen, kun om der er en.</summary>
public class AiServerDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ServerType { get; set; } = string.Empty;
    public string TypeDisplayName { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public bool HasApiKey { get; set; }
    public int RequestTimeoutSeconds { get; set; }
    public bool IsActive { get; set; }
    public bool AllowModelManagement { get; set; }

    /// <summary>Unknown, Ok eller Error.</summary>
    public string LastStatus { get; set; } = string.Empty;

    public string? LastStatusMessage { get; set; }
    public DateTime? LastCheckedAt { get; set; }
    public string? Version { get; set; }

    /// <summary>Det, serverens adapter kan, fx ListModels, PullModel, DeleteModel (AiServerCapabilities i api).</summary>
    public List<string> Capabilities { get; set; } = [];

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
