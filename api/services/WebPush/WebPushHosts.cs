namespace api.Services.WebPush;

/// <summary>
/// De push-tjenester, appen sender til (ren hjælper). Adressen kommer fra browseren, så uden listen kunne en bruger få api til at sende
/// til en tjeneste i det lokale net (SSRF, connections.md regel 12). Kun https på port 443 hos Googles (Chrome og browsere bygget på den),
/// Microsofts (Edge på Windows), Apples (Safari) og Mozillas (Firefox) push-tjenester.
/// </summary>
public static class WebPushHosts
{
    private static readonly string[] Exact = ["fcm.googleapis.com", "android.googleapis.com"];
    private static readonly string[] Suffixes = [".notify.windows.com", ".push.apple.com", ".push.services.mozilla.com"];

    /// <summary>Adressen som Uri, når den er til en kendt push-tjeneste over https, ellers null.</summary>
    public static Uri? Validate(string? endpoint)
    {
        if (!Uri.TryCreate(endpoint?.Trim(), UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || uri.Port != 443 ||
            !string.IsNullOrEmpty(uri.UserInfo))
        {
            return null;
        }

        var host = uri.IdnHost.ToLowerInvariant();
        return Exact.Contains(host) || Suffixes.Any(x => host.EndsWith(x, StringComparison.Ordinal)) ? uri : null;
    }
}
