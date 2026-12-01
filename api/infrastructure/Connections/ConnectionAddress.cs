namespace api.Infrastructure.Connections;

/// <summary>Adresser til forbindelser, som en administrator skriver ind (connections.md regel 7: kun http og https).</summary>
public static class ConnectionAddress
{
    /// <summary>
    /// Godkender kun absolutte http- og https-adresser med en host og uden brugernavn, adgangskode, query og fragment,
    /// så der aldrig gemmes en secret i adressen. Fjerner mellemrum og / til sidst.
    /// </summary>
    public static bool TryNormalizeHttpUrl(string? value, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var trimmed = value.Trim().TrimEnd('/');
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            string.IsNullOrEmpty(uri.Host) ||
            !string.IsNullOrEmpty(uri.UserInfo) ||
            !string.IsNullOrEmpty(uri.Query) ||
            !string.IsNullOrEmpty(uri.Fragment))
        {
            return false;
        }

        normalized = trimmed;
        return true;
    }
}
