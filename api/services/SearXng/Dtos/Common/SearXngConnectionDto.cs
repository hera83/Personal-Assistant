namespace api.Services.SearXng.Dtos.Common;

/// <summary>Forbindelsen til en SearXNG-instans, som gives med ved hvert kald (connections.md). Nøglen må aldrig logges.</summary>
public sealed class SearXngConnectionDto
{
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Sendes som "Authorization: Bearer", fx til en reverse proxy foran SearXNG. Null uden nøgle.</summary>
    public string? ApiKey { get; set; }

    public int RequestTimeoutSeconds { get; set; } = 15;
}
