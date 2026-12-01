namespace api.Services.WebPush;

/// <summary>base64url uden udfyldning (RFC 4648 afsnit 5), som Web Push og JWT bruger.</summary>
public static class Base64Url
{
    public static string Encode(ReadOnlySpan<byte> data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>Afkoder base64url med eller uden udfyldning. Kaster FormatException for ugyldig tekst.</summary>
    public static byte[] Decode(string text)
    {
        var value = text.Trim().Replace('-', '+').Replace('_', '/');
        value = value.PadRight(value.Length + (4 - value.Length % 4) % 4, '=');
        return Convert.FromBase64String(value);
    }

    public static bool TryDecode(string? text, out byte[] data)
    {
        data = [];
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        try
        {
            data = Decode(text);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
