using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace api.Services.WebPush;

/// <summary>
/// VAPID (RFC 8292), ren hjælper: et JWT signeret med appens private nøgle (ES256), som viser push-tjenesten, hvem der sender. Headeren
/// Authorization er "vapid t=&lt;token&gt;, k=&lt;offentlig nøgle&gt;". Tokenet gælder for push-tjenestens adresse (aud) og højst 24 timer.
/// </summary>
public static class VapidToken
{
    private static readonly string Header = Base64Url.Encode(Encoding.UTF8.GetBytes("{\"typ\":\"JWT\",\"alg\":\"ES256\"}"));

    /// <summary>Tokenet til push-tjenesten audience (fx "https://fcm.googleapis.com") med kontakten subject (mailto: eller https:).</summary>
    public static string Create(string audience, string subject, DateTimeOffset expires, VapidKeys keys)
    {
        var claims = JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object>
        {
            ["aud"] = audience,
            ["exp"] = expires.ToUnixTimeSeconds(),
            ["sub"] = subject
        });
        var signingInput = $"{Header}.{Base64Url.Encode(claims)}";
        using var key = keys.CreateSigningKey();
        var signature = key.SignData(Encoding.ASCII.GetBytes(signingInput), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        return $"{signingInput}.{Base64Url.Encode(signature)}";
    }

    /// <summary>Værdien til headeren Authorization.</summary>
    public static string Authorization(string token, VapidKeys keys) =>
        string.Create(CultureInfo.InvariantCulture, $"vapid t={token}, k={keys.PublicKey}");

    /// <summary>Push-tjenestens adresse uden sti: skema, værtsnavn og evt. port (claimet aud).</summary>
    public static string Audience(Uri endpoint) => endpoint.GetLeftPart(UriPartial.Authority);
}
