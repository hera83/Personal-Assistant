using System.Security.Cryptography;
using System.Text;

namespace api.Infrastructure.Connections;

/// <summary>
/// Krypterer secrets til forbindelser (API-nøgler og adgangskoder) med AES-256-GCM og nøglen i Connections:EncryptionKey
/// (connections.md regel 2). Bruges kun af repositories, der gemmer forbindelser.
/// </summary>
public class ConnectionSecretProtector(IConfiguration configuration)
{
    public const string KeyName = "Connections:EncryptionKey";
    private const string Prefix = "v1:";
    private const int NonceSize = 12;
    private const int TagSize = 16;

    public string Protect(string plaintext)
    {
        var key = Key();
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var plain = Encoding.UTF8.GetBytes(plaintext);
        var cipher = new byte[plain.Length];
        var tag = new byte[TagSize];
        using (var aes = new AesGcm(key, TagSize))
        {
            aes.Encrypt(nonce, plain, cipher, tag);
        }

        return Prefix + Convert.ToBase64String([.. nonce, .. cipher, .. tag]);
    }

    public string Unprotect(string protectedValue)
    {
        if (!protectedValue.StartsWith(Prefix, StringComparison.Ordinal))
        {
            throw new ConnectionSecretException("En gemt secret har et ukendt format.");
        }

        byte[] data;
        try
        {
            data = Convert.FromBase64String(protectedValue[Prefix.Length..]);
        }
        catch (FormatException)
        {
            throw new ConnectionSecretException("En gemt secret er ødelagt.");
        }

        if (data.Length < NonceSize + TagSize)
        {
            throw new ConnectionSecretException("En gemt secret er ødelagt.");
        }

        var nonce = data.AsSpan(0, NonceSize);
        var cipher = data.AsSpan(NonceSize, data.Length - NonceSize - TagSize);
        var tag = data.AsSpan(data.Length - TagSize);
        var plain = new byte[cipher.Length];
        try
        {
            using var aes = new AesGcm(Key(), TagSize);
            aes.Decrypt(nonce, cipher, tag, plain);
        }
        catch (AuthenticationTagMismatchException)
        {
            throw new ConnectionSecretException(
                $"En gemt secret kan ikke dekrypteres. {KeyName} er ændret eller mistet, så nøglen eller adgangskoden skal skrives ind igen.");
        }

        return Encoding.UTF8.GetString(plain);
    }

    private byte[] Key()
    {
        var value = configuration[KeyName];
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ConnectionSecretException($"{KeyName} er ikke sat. Den skal være 32 tilfældige bytes i base64.");
        }

        try
        {
            var key = Convert.FromBase64String(value);
            return key.Length == 32 ? key : throw new FormatException();
        }
        catch (FormatException)
        {
            throw new ConnectionSecretException($"{KeyName} skal være 32 bytes i base64.");
        }
    }
}
