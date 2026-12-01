using api.Data.Models;

namespace api.Repositories.WebSearchProviders.Dtos;

/// <summary>Søgetjenesten til visning. Aldrig nøglen, kun om der er en (connections.md regel 3).</summary>
public class WebSearchProviderDto
{
    public Guid Id { get; set; }
    public string ProviderType { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public bool HasApiKey { get; set; }
    public string Language { get; set; } = string.Empty;
    public WebSearchSafeSearch SafeSearch { get; set; }
    public int RequestTimeoutSeconds { get; set; }
    public bool IsActive { get; set; }
    public ConnectionStatus LastStatus { get; set; }
    public string? LastStatusMessage { get; set; }
    public DateTime? LastCheckedAt { get; set; }
    public string? Version { get; set; }
    public DateTime UpdatedAt { get; set; }
}
