using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace api.Services.WebPush;

/// <summary>
/// Krypteringen af en push-besked (RFC 8291 med indholdskodningen aes128gcm fra RFC 8188), ren hjælper. Beskeden krypteres med browserens
/// offentlige nøgle og hemmelighed, så push-tjenesten ikke kan læse den. Testene bruger eksemplet i RFC 8291 Appendix A (salt og nøgle).
/// </summary>
public static class WebPushEncryption
{
    /// <summary>Postens største størrelse i headeren. Beskeden er altid én post.</summary>
    public const int RecordSize = 4096;

    /// <summary>Den største besked, der kan være i én post: 4096 - 16 (tag) - 1 (afslutningen 0x02) - 86 (headeren).</summary>
    public const int MaxPayloadBytes = RecordSize - 16 - 1 - 86;

    private static readonly byte[] KeyInfoPrefix = Encoding.ASCII.GetBytes("WebPush: info\0");
    private static readonly byte[] CekInfo = Encoding.ASCII.GetBytes("Content-Encoding: aes128gcm\0");
    private static readonly byte[] NonceInfo = Encoding.ASCII.GetBytes("Content-Encoding: nonce\0");

    /// <summary>
    /// Krypterer payload til browserens nøgle (P-256, 65 bytes ukomprimeret) og hemmelighed (16 bytes). Giver hele kroppen: headeren
    /// (salt, postens størrelse og appens midlertidige offentlige nøgle) og den krypterede post. salt og serverKey gives kun i tests.
    /// </summary>
    public static byte[] Encrypt(ReadOnlySpan<byte> payload, byte[] userAgentPublicKey, byte[] authSecret, byte[]? salt = null, ECDiffieHellman? serverKey = null)
    {
        if (payload.Length > MaxPayloadBytes)
        {
            throw new ArgumentException($"Beskeden må højst være {MaxPayloadBytes} bytes.", nameof(payload));
        }

        if (userAgentPublicKey.Length != 65 || userAgentPublicKey[0] != 0x04)
        {
            throw new ArgumentException("Browserens nøgle skal være en ukomprimeret P-256-nøgle på 65 bytes.", nameof(userAgentPublicKey));
        }

        if (authSecret.Length != 16)
        {
            throw new ArgumentException("Browserens hemmelighed skal være 16 bytes.", nameof(authSecret));
        }

        using var ownKey = serverKey is null ? ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256) : null;
        var key = serverKey ?? ownKey!;
        var serverPublicKey = PublicKey(key.ExportParameters(false));

        using var userAgentKey = ECDiffieHellman.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint { X = userAgentPublicKey[1..33], Y = userAgentPublicKey[33..65] }
        });
        var ecdhSecret = key.DeriveRawSecretAgreement(userAgentKey.PublicKey);

        // IKM = HKDF(salt = auth_secret, ikm = ecdh_secret, info = "WebPush: info" || 0x00 || ua_public || as_public, L = 32)
        byte[] keyInfo = [.. KeyInfoPrefix, .. userAgentPublicKey, .. serverPublicKey];
        var ikm = HKDF.DeriveKey(HashAlgorithmName.SHA256, ecdhSecret, 32, authSecret, keyInfo);

        salt ??= RandomNumberGenerator.GetBytes(16);
        var cek = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 16, salt, CekInfo);
        var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 12, salt, NonceInfo);

        // Én post: beskeden og afslutningen 0x02 (den sidste post), uden udfyldning.
        var plaintext = new byte[payload.Length + 1];
        payload.CopyTo(plaintext);
        plaintext[^1] = 0x02;
        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[16];
        using (var aes = new AesGcm(cek, tag.Length))
        {
            aes.Encrypt(nonce, plaintext, ciphertext, tag);
        }

        // Headeren (RFC 8188): salt (16) || postens størrelse (4, big endian) || længden af nøglen (1) || appens offentlige nøgle (65).
        var body = new byte[16 + 4 + 1 + serverPublicKey.Length + ciphertext.Length + tag.Length];
        salt.CopyTo(body, 0);
        BinaryPrimitives.WriteUInt32BigEndian(body.AsSpan(16, 4), RecordSize);
        body[20] = (byte)serverPublicKey.Length;
        serverPublicKey.CopyTo(body, 21);
        ciphertext.CopyTo(body, 21 + serverPublicKey.Length);
        tag.CopyTo(body, 21 + serverPublicKey.Length + ciphertext.Length);
        return body;
    }

    /// <summary>En offentlig P-256-nøgle som 65 bytes ukomprimeret: 0x04 || X || Y.</summary>
    public static byte[] PublicKey(ECParameters parameters) => [0x04, .. parameters.Q.X!, .. parameters.Q.Y!];
}
