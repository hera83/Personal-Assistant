namespace api.Tools.DateAndTime.Dtos;

/// <summary>Et tidspunkt både i en tidszone og i UTC, så modellen kan bruge det, en ekstern funktion kræver, uden selv at regne (step 92).</summary>
public class UtcTimeDto
{
    /// <summary>Tidspunktet i tidszonen med forskydning, fx 2026-12-09T15:05:00+01:00.</summary>
    public string Local { get; set; } = string.Empty;

    /// <summary>Tidspunktet i UTC som ISO 8601 med Z, fx 2026-12-09T14:05:00Z. Brug den, når en funktion kræver UTC.</summary>
    public string Utc { get; set; } = string.Empty;

    /// <summary>Sekunder siden 1970-01-01 UTC.</summary>
    public long UnixSeconds { get; set; }

    /// <summary>Tidszonen, <see cref="Local"/> er regnet i.</summary>
    public string TimeZone { get; set; } = string.Empty;

    /// <summary>Forskydningen fra UTC i tidszonen på det tidspunkt, fx +01:00.</summary>
    public string UtcOffset { get; set; } = string.Empty;

    public bool IsDaylightSavingTime { get; set; }

    /// <summary>Ugedagen i tidszonen.</summary>
    public string Weekday { get; set; } = string.Empty;

    /// <summary>Klokkeslættet findes to gange (når uret stilles tilbage). Så er det tolket som normaltid.</summary>
    public bool Ambiguous { get; set; }

    /// <summary>En sætning, modellen kan bruge direkte, fx "2026-12-09 15:05 i Europe/Copenhagen (+01:00) er 2026-12-09 14:05 UTC."</summary>
    public string Summary { get; set; } = string.Empty;
}
