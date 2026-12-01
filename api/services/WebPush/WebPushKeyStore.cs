using System.Net;
using System.Text.Json;
using api.Infrastructure.Connections;

namespace api.Services.WebPush;

/// <summary>
/// Appens VAPID-nøgler (singleton). WebPush:PublicKey og WebPush:PrivateKey bruges, når de er sat. Ellers læses nøglerne fra
/// app_dbs/keys/vapid.json, og findes filen ikke (eller kan den ikke læses), laves et nyt par, som gemmes der med den private nøgle krypteret
/// med Connections:EncryptionKey. Så følger nøglerne med i backuppen af app_dbs, og installationen får ikke et trin mere. Nye nøgler gør
/// browsernes abonnementer ugyldige, og browseren tegner et nyt af sig selv næste gang appen åbnes.
/// </summary>
public sealed class WebPushKeyStore(IConfiguration configuration, IHostEnvironment environment, ConnectionSecretProtector protector, ILogger<WebPushKeyStore> logger)
{
    public const string PublicKeyName = "WebPush:PublicKey";
    public const string PrivateKeyName = "WebPush:PrivateKey";

    private readonly Lock _lock = new();
    private VapidKeys? _keys;

    /// <summary>Stien til filen med de genererede nøgler.</summary>
    public string FilePath => Path.Combine(environment.ContentRootPath, "app_dbs", "keys", "vapid.json");

    /// <summary>Nøglerne. Kaster WebPushException (500), når nøglerne i konfigurationen ikke kan bruges.</summary>
    public VapidKeys Get()
    {
        lock (_lock)
        {
            return _keys ??= Load();
        }
    }

    private VapidKeys Load()
    {
        var publicKey = configuration[PublicKeyName];
        var privateKey = configuration[PrivateKeyName];
        if (!string.IsNullOrWhiteSpace(publicKey) || !string.IsNullOrWhiteSpace(privateKey))
        {
            var configured = new VapidKeys(publicKey?.Trim() ?? string.Empty, privateKey?.Trim() ?? string.Empty);
            return configured.IsValid()
                ? configured
                : throw new WebPushException(HttpStatusCode.InternalServerError,
                    $"{PublicKeyName} og {PrivateKeyName} skal begge være sat og høre sammen (P-256 som base64url), eller begge være tomme, så appen selv laver nøglerne.");
        }

        if (File.Exists(FilePath))
        {
            try
            {
                var stored = JsonSerializer.Deserialize<StoredKeys>(File.ReadAllText(FilePath));
                var keys = stored is null ? null : new VapidKeys(stored.PublicKey, protector.Unprotect(stored.PrivateKey));
                if (keys is not null && keys.IsValid())
                {
                    return keys;
                }
            }
            catch (Exception ex) when (ex is JsonException or ConnectionSecretException or IOException)
            {
                logger.LogWarning("The VAPID keys in app_dbs/keys/vapid.json could not be read ({Error}). New keys are generated, and devices subscribe again.",
                    ex.GetType().Name);
            }
        }

        var generated = VapidKeys.Generate();
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(new StoredKeys(generated.PublicKey, protector.Protect(generated.PrivateKey))));
        logger.LogInformation("Generated new VAPID keys for Web Push in app_dbs/keys/vapid.json");
        return generated;
    }

    private sealed record StoredKeys(string PublicKey, string PrivateKey);
}
