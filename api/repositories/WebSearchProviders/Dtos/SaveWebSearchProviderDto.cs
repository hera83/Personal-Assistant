using api.Data.Models;
using api.Infrastructure.Connections;

namespace api.Repositories.WebSearchProviders.Dtos;

/// <summary>Søgetjenesten, som den gemmes. Adressen er allerede godkendt (ConnectionAddress).</summary>
public class SaveWebSearchProviderDto
{
    public string ProviderType { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public SecretChange ApiKeyChange { get; set; } = SecretChange.Keep;

    /// <summary>Den nye nøgle i klartekst, når ApiKeyChange er Replace.</summary>
    public string? NewApiKey { get; set; }

    public string Language { get; set; } = string.Empty;
    public WebSearchSafeSearch SafeSearch { get; set; }
    public int RequestTimeoutSeconds { get; set; }
    public bool IsActive { get; set; }
}
