namespace api.Extensions;

/// <summary>
/// Omregning mellem UTC og en tidszones lokale tid (ren hjælper, step 21). Tider gemmes i UTC, men påmindelser og aftaler regnes i dansk tid
/// (serverens tidszone, docker.md regel 11-13), så klokkeslættet holder hen over skift til og fra sommertid.
/// </summary>
public static class TimeZoneHelper
{
    public static DateTime ToLocal(DateTime utc, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone);

    /// <summary>
    /// Et lokalt tidspunkt som UTC. Et tidspunkt, der ikke findes, fordi uret stilles frem, flyttes frem med springet (02.30 bliver 03.30),
    /// og et tidspunkt, der findes to gange, fordi uret stilles tilbage, er det første (sommertid).
    /// </summary>
    public static DateTime ToUtc(DateTime local, TimeZoneInfo zone)
    {
        var value = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        if (zone.IsInvalidTime(value))
        {
            value += zone.GetUtcOffset(value.AddHours(6)) - zone.GetUtcOffset(value.AddHours(-6));
        }

        if (zone.IsAmbiguousTime(value))
        {
            return DateTime.SpecifyKind(value - zone.GetAmbiguousTimeOffsets(value).Max(), DateTimeKind.Utc);
        }

        return TimeZoneInfo.ConvertTimeToUtc(value, zone);
    }

    /// <summary>Starten af en lokal dag (kl. 00.00 i tidszonen) som UTC.</summary>
    public static DateTime StartOfDayUtc(DateOnly date, TimeZoneInfo zone) => ToUtc(date.ToDateTime(TimeOnly.MinValue), zone);
}
