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

    /// <summary>Teksten uden de tegn, XML ikke kan rumme (kontroltegn og surrogater uden par), så den altid kan gemmes i et Word- eller Excel-dokument.</summary>
    public static string ToXmlSafe(this string text)
    {
        if (text.All(IsXmlChar) && !text.Any(char.IsSurrogate))
        {
            return text;
        }

        var result = new System.Text.StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                result.Append(c).Append(text[++i]);
            }
            else if (!char.IsSurrogate(c) && IsXmlChar(c))
            {
                result.Append(c);
            }
        }

        return result.ToString();
    }

    private static bool IsXmlChar(char c) => c is '\t' or '\n' or '\r' || (c >= 0x20 && c != '￾' && c != '￿');
}
