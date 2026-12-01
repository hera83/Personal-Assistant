namespace api.Extensions;

/// <summary>Billedtyper genkendt på filens første bytes (files.md regel 8), så en fil ikke kan udgive sig for at være et billede.</summary>
public static class ImageFileHelper
{
    /// <summary>Så mange bytes skal læses for at genkende typerne.</summary>
    public const int HeaderLength = 12;

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>"image/png", "image/jpeg" eller "image/webp", eller null for alt andet (fx SVG, som kan indeholde scripts).</summary>
    public static string? DetectContentType(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith(Png))
        {
            return "image/png";
        }

        if (header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
        {
            return "image/jpeg";
        }

        if (header.Length >= 12 && header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8))
        {
            return "image/webp";
        }

        return null;
    }

    /// <summary>Typen for en filendelse (med punktum, små bogstaver), eller null, når endelsen ikke er et tilladt billede.</summary>
    public static string? ContentTypeForExtension(string extension) => extension switch
    {
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".webp" => "image/webp",
        _ => null
    };
}
