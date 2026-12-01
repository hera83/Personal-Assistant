using System.Security.Cryptography;

namespace api.Services.WebPush;

/// <summary>
/// Appens VAPID-nøglepar (P-256) som base64url: den offentlige som 65 bytes ukomprimeret og den private som 32 bytes. En klasse og ikke en
/// record, så ToString aldrig viser den private nøgle.
/// </summary>
public sealed class VapidKeys(string publicKey, string privateKey)
{
    public string PublicKey { get; } = publicKey;

    public string PrivateKey { get; } = privateKey;

    /// <summary>Et nyt nøglepar.</summary>
    public static VapidKeys Generate()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var parameters = key.ExportParameters(true);
        return new VapidKeys(Base64Url.Encode(WebPushEncryption.PublicKey(parameters)), Base64Url.Encode(parameters.D!));
    }

    /// <summary>Tjekker, at nøglerne kan bruges, og at den offentlige passer til den private: en signatur med den private skal kunne verificeres med den offentlige.</summary>
    public bool IsValid()
    {
        if (!Base64Url.TryDecode(PublicKey, out var publicKey) || publicKey.Length != 65 || publicKey[0] != 0x04 ||
            !Base64Url.TryDecode(PrivateKey, out var privateKey) || privateKey.Length != 32)
        {
            return false;
        }

        try
        {
            var data = "VAPID"u8.ToArray();
            using var signer = CreateSigningKey();
            var signature = signer.SignData(data, HashAlgorithmName.SHA256);
            using var verifier = ECDsa.Create(new ECParameters
            {
                Curve = ECCurve.NamedCurves.nistP256,
                Q = new ECPoint { X = publicKey[1..33], Y = publicKey[33..65] }
            });
            return verifier.VerifyData(data, signature, HashAlgorithmName.SHA256);
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    public override string ToString() => $"VapidKeys({PublicKey})";

    public ECDsa CreateSigningKey()
    {
        var publicKey = Base64Url.Decode(PublicKey);
        return ECDsa.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            D = Base64Url.Decode(PrivateKey),
            Q = new ECPoint { X = publicKey[1..33], Y = publicKey[33..65] }
        });
    }
}
