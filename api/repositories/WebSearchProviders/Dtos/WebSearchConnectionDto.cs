using api.Data.Models;

namespace api.Repositories.WebSearchProviders.Dtos;

/// <summary>
/// Forbindelsen til søgetjenesten med den dekrypterede nøgle (connections.md regel 4). Gives kun videre til servicen ved hvert kald
/// og må aldrig logges eller sendes ud af appen.
/// </summary>
public class WebSearchConnectionDto
{
    public Guid Id { get; set; }
    public string ProviderType { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string? ApiKey { get; set; }
    public string Language { get; set; } = string.Empty;
    public WebSearchSafeSearch SafeSearch { get; set; }
    public int RequestTimeoutSeconds { get; set; }
    public bool IsActive { get; set; }
}
