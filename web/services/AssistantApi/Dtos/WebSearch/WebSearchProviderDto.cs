namespace web.Services.AssistantApi.Dtos.WebSearch;

/// <summary>Søgetjenesten fra api. Aldrig nøglen, kun om der er en.</summary>
public class WebSearchProviderDto
{
    public Guid Id { get; set; }
    public string ProviderType { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public bool HasApiKey { get; set; }
    public string Language { get; set; } = string.Empty;

    /// <summary>Off, Moderate eller Strict.</summary>
    public string SafeSearch { get; set; } = string.Empty;

    public int RequestTimeoutSeconds { get; set; }
    public bool IsActive { get; set; }

    /// <summary>Unknown, Ok eller Error.</summary>
    public string LastStatus { get; set; } = string.Empty;

    public string? LastStatusMessage { get; set; }
    public DateTime? LastCheckedAt { get; set; }
    public string? Version { get; set; }
    public DateTime UpdatedAt { get; set; }
}
