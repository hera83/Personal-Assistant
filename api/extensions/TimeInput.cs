using System.Globalization;
using System.Text.RegularExpressions;

namespace api.Extensions;

/// <summary>Hvad et tidspunkt som tekst var: et lokalt klokkeslæt uden zone, UTC med Z, en forskydning som +01:00 eller et Unix-tidsstempel.</summary>
public enum TimeInputKind
{
    /// <summary>Et klokkeslæt uden zone. Det hører til den tidszone, kalderen vælger.</summary>
    Local,

    /// <summary>Slutter på Z.</summary>
    Utc,

    /// <summary>Slutter på en forskydning som +01:00, -05:00 eller +0530.</summary>
    Offset,

    /// <summary>Sekunder (10 cifre) eller millisekunder (13 cifre) siden 1970-01-01 UTC.</summary>
    Unix
}

/// <summary>
/// Et tidspunkt læst fra tekst (ren hjælper, step 92). Sprogmodeller og eksterne funktioner skriver tider på mange måder, og en tid med Z, en forskydning
/// eller et Unix-tidsstempel er et bestemt øjeblik, mens en tid uden zone først får et øjeblik, når en tidszone vælges (<see cref="Resolve"/>).
/// </summary>
public sealed record TimeInput
{
    // Tid uden zone: dato og klokkeslæt med T eller mellemrum, sekunder og brøkdele af sekunder valgfrit, og punktum som kolon i klokkeslættet ("14.30").
    private static readonly string[] LocalFormats =
    [
        "yyyy-MM-ddTH:mm", "yyyy-MM-ddTH:mm:ss", "yyyy-MM-ddTH:mm:ss.FFFFFFF",
        "yyyy-MM-dd H:mm", "yyyy-MM-dd H:mm:ss", "yyyy-MM-dd H:mm:ss.FFFFFFF",
        "yyyy-MM-ddTH.mm", "yyyy-MM-dd H.mm"
    ];

    // Z eller en forskydning til sidst. Den lazy gruppe lader klokkeslættet stå tilbage, og en ren dato (2026-12-09) har ingen tid og afvises bagefter.
    private static readonly Regex Suffix = new(@"^(?<time>.+?)\s*(?:(?<z>[zZ])|(?<sign>[+-])(?<hours>\d{2})(?::?(?<minutes>\d{2}))?)$", RegexOptions.Compiled);

    private const long MaxUnixSeconds = 253402300799; // 9999-12-31T23:59:59Z

    public TimeInputKind Kind { get; init; }

    /// <summary>Klokkeslættet uden zone (<see cref="TimeInputKind.Local"/>). Ellers det samme som <see cref="Instant"/> i dets egen forskydning.</summary>
    public DateTime Local { get; init; }

    /// <summary>Øjeblikket, når tiden havde en zone (Z, forskydning eller Unix-tidsstempel). Ved en tid uden zone er den ikke sat.</summary>
    public DateTimeOffset Instant { get; init; }

    /// <summary>Om tiden skal have en tidszone, før den er et øjeblik.</summary>
    public bool NeedsZone => Kind == TimeInputKind.Local;

    /// <summary>Om teksten havde brøkdele af sekunder (så svaret også skal have dem).</summary>
    public bool HasFraction { get; init; }

    public static bool TryParse(string? text, out TimeInput result)
    {
        result = default!;
        var value = text?.Trim();
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        if (value.All(char.IsAsciiDigit))
        {
            return TryParseUnix(value, out result);
        }

        var suffix = Suffix.Match(value);
        if (suffix.Success && TryParseLocal(suffix.Groups["time"].Value, out var zoned, out var zonedFraction))
        {
            if (suffix.Groups["z"].Success)
            {
                result = new TimeInput
                {
                    Kind = TimeInputKind.Utc,
                    Local = zoned,
                    Instant = new DateTimeOffset(zoned, TimeSpan.Zero),
                    HasFraction = zonedFraction
                };
                return true;
            }

            var hours = int.Parse(suffix.Groups["hours"].Value, CultureInfo.InvariantCulture);
            var minutes = suffix.Groups["minutes"].Success ? int.Parse(suffix.Groups["minutes"].Value, CultureInfo.InvariantCulture) : 0;
            if (hours > 14 || minutes > 59)
            {
                return false;
            }

            var offset = new TimeSpan(hours, minutes, 0);
            if (suffix.Groups["sign"].Value == "-")
            {
                offset = -offset;
            }

            result = new TimeInput
            {
                Kind = TimeInputKind.Offset,
                Local = zoned,
                Instant = new DateTimeOffset(zoned, offset),
                HasFraction = zonedFraction
            };
            return true;
        }

        if (TryParseLocal(value, out var local, out var fraction))
        {
            result = new TimeInput { Kind = TimeInputKind.Local, Local = local, HasFraction = fraction };
            return true;
        }

        return false;
    }

    /// <summary>
    /// Øjeblikket i den tidszone, en tid uden zone hører til. En tid med zone har sit eget øjeblik, og zonen bruges ikke.
    /// <paramref name="exists"/> er falsk, når klokkeslættet ikke findes, fordi uret stilles frem. <paramref name="ambiguous"/> er sand, når det findes to
    /// gange, fordi uret stilles tilbage, og så er det tolket som normaltid (zonens standardtid).
    /// </summary>
    public DateTimeOffset Resolve(TimeZoneInfo zone, out bool exists, out bool ambiguous)
    {
        exists = true;
        ambiguous = false;
        if (!NeedsZone)
        {
            return Instant;
        }

        if (zone.IsInvalidTime(Local))
        {
            exists = false;
            return new DateTimeOffset(Local, TimeSpan.Zero);
        }

        ambiguous = zone.IsAmbiguousTime(Local);
        return new DateTimeOffset(Local, zone.GetUtcOffset(Local));
    }

    private static bool TryParseUnix(string digits, out TimeInput result)
    {
        result = default!;
        if (digits.Length is not (10 or 13) || !long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
        {
            return false;
        }

        var seconds = digits.Length == 13 ? number / 1000 : number;
        if (seconds > MaxUnixSeconds)
        {
            return false;
        }

        var instant = digits.Length == 13 ? DateTimeOffset.FromUnixTimeMilliseconds(number) : DateTimeOffset.FromUnixTimeSeconds(number);
        result = new TimeInput { Kind = TimeInputKind.Unix, Local = instant.UtcDateTime, Instant = instant, HasFraction = digits.Length == 13 && number % 1000 != 0 };
        return true;
    }

    private static bool TryParseLocal(string text, out DateTime local, out bool hasFraction)
    {
        var parsed = DateTime.TryParseExact(text.Trim(), LocalFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out local);
        hasFraction = parsed && local.Ticks % TimeSpan.TicksPerSecond != 0;
        return parsed;
    }
}
