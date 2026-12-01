using System.Security.Cryptography;
using System.Text;

namespace api.Infrastructure.Authentication;

public static class ApiKeyGenerator
{
    private const string Prefix = "ak_";

    public static string GenerateKey() => Prefix + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));

    public static string Hash(string key) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)));

    public static string Preview(string key) => key[..Math.Min(12, key.Length)] + "…";
}
