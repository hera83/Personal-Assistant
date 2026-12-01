namespace web.Services.AssistantApi.Dtos.WebSearch;

public class SaveWebSearchRequestDto
{
    public string ProviderType { get; set; } = "SearXng";
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Keep, Replace (med NewApiKey) eller Clear.</summary>
    public string ApiKeyChange { get; set; } = "Keep";

    public string? NewApiKey { get; set; }
    public string Language { get; set; } = "da";

    /// <summary>Off, Moderate eller Strict.</summary>
    public string SafeSearch { get; set; } = "Moderate";

    public int RequestTimeoutSeconds { get; set; } = 15;
    public bool IsActive { get; set; } = true;
}
