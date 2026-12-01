namespace api.Extensions;

public static class StringExtensions
{
    /// <summary>Teksten på én linje uden ekstra mellemrum, afkortet ved et ord med " …", når den er længere end length.</summary>
    public static string ToExcerpt(this string text, int length)
    {
        var line = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (line.Length <= length)
        {
            return line;
        }

        var cut = line.LastIndexOf(' ', length);
        return (cut > length / 2 ? line[..cut] : line[..length]) + " …";
    }

    /// <summary>Højst maxChars tegn uden at dele et tegn, der fylder to (et surrogatpar, fx en emoji), så teksten stadig er gyldig UTF-16.</summary>
    public static string Truncate(this string text, int maxChars)
    {
        if (text.Length <= maxChars)
        {
            return text;
        }

        var cut = Math.Max(0, maxChars);
        if (cut > 0 && char.IsHighSurrogate(text[cut - 1]))
        {
            cut--;
        }

        return text[..cut];
    }
}
