using System.Globalization;

namespace web.Extensions;

public static class DateTimeExtensions
{
    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    /// <summary>Et UTC-tidspunkt vist i lokal tid på dansk, fx "25. nov. 2026 10.15" (views.md regel 12).</summary>
    public static string ToLocalDisplay(this DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime().ToString("d. MMM yyyy HH.mm", Danish);

    /// <summary>
    /// Et tidspunkt for en påmindelse i lokal tid: "i dag kl. 14.30", "i morgen kl. 09.00", "i går kl. 08.15", ugedagen inden for en uge
    /// ("fredag kl. 09.00") og ellers datoen ("4. dec. kl. 09.00", med år, når det ikke er i år).
    /// </summary>
    public static string ToReminderDisplay(this DateTime utc, DateTime nowUtc)
    {
        var local = DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime();
        var today = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc).ToLocalTime().Date;
        var time = local.ToString("HH.mm", Danish);
        return (local.Date - today).Days switch
        {
            0 => $"i dag kl. {time}",
            1 => $"i morgen kl. {time}",
            -1 => $"i går kl. {time}",
            > 1 and < 7 => $"{local.ToString("dddd", Danish)} kl. {time}",
            _ => $"{local.ToString(local.Year == today.Year ? "d. MMM" : "d. MMM yyyy", Danish)} kl. {time}"
        };
    }

    /// <summary>
    /// Et tidspunkt i lokal tid som UTC. Et tidspunkt, der ikke findes, fordi uret stilles frem, flyttes frem med springet (02.30 bliver 03.30),
    /// og et tidspunkt, der findes to gange, fordi uret stilles tilbage, er det første (sommertid).
    /// </summary>
    public static DateTime LocalToUtc(this DateTime local)
    {
        var zone = TimeZoneInfo.Local;
        var value = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        if (zone.IsInvalidTime(value))
        {
            value += zone.GetUtcOffset(value.AddHours(6)) - zone.GetUtcOffset(value.AddHours(-6));
        }

        return zone.IsAmbiguousTime(value)
            ? DateTime.SpecifyKind(value - zone.GetAmbiguousTimeOffsets(value).Max(), DateTimeKind.Utc)
            : TimeZoneInfo.ConvertTimeToUtc(value, zone);
    }

    /// <summary>Tidspunktet for en besked i lokal tid: kun klokkeslættet i dag ("14.05"), ellers med dato ("24. nov. 14.05").</summary>
    public static string ToMessageTimeDisplay(this DateTime utc, DateTime nowUtc)
    {
        var local = DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime();
        var today = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc).ToLocalTime().Date;
        return local.ToString(local.Date == today ? "HH.mm" : "d. MMM HH.mm", Danish);
    }
}
