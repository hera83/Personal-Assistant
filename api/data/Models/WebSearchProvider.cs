namespace api.Data.Models;

/// <summary>
/// Søgetjenesten til websøgning, som en administrator sætter op under Indstillinger → Websøgning (connections.md).
/// Der er højst én: tjenesten gælder alle brugere, ligesom AI-serverne.
/// </summary>
public class WebSearchProvider : EntityBase
{
    /// <summary>Typen af søgetjeneste (WebSearchProviderTypes). I dag kun SearXNG.</summary>
    public string ProviderType { get; set; } = WebSearchProviderTypes.SearXng;

    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>En nøgle til fx en reverse proxy foran søgetjenesten, krypteret med Connections:EncryptionKey. Null uden nøgle.</summary>
    public string? EncryptedApiKey { get; set; }

    /// <summary>Sproget, der søges på, fx "da", eller "all" for alle sprog.</summary>
    public string Language { get; set; } = "da";

    public WebSearchSafeSearch SafeSearch { get; set; } = WebSearchSafeSearch.Moderate;

    public int RequestTimeoutSeconds { get; set; } = 15;

    public bool IsActive { get; set; } = true;

    public ConnectionStatus LastStatus { get; set; } = ConnectionStatus.Unknown;

    public string? LastStatusMessage { get; set; }

    public DateTime? LastCheckedAt { get; set; }

    public string? Version { get; set; }
}
