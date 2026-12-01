using System.Globalization;

namespace web.Extensions;

public static class Int64Extensions
{
    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    /// <summary>En størrelse i bytes på dansk med decimal-enheder, fx "270,9 MB" eller "8,02 GB".</summary>
    public static string ToByteSizeDisplay(this long bytes) => bytes switch
    {
        >= 1_000_000_000 => (bytes / 1e9).ToString(bytes >= 10_000_000_000 ? "0.0" : "0.00", Danish) + " GB",
        >= 1_000_000 => (bytes / 1e6).ToString("0.0", Danish) + " MB",
        >= 1_000 => (bytes / 1e3).ToString("0", Danish) + " kB",
        _ => bytes.ToString(Danish) + " B"
    };
}
