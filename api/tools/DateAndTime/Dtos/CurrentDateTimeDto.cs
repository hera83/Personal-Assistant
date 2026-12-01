namespace api.Tools.DateAndTime.Dtos;

public class CurrentDateTimeDto
{
    /// <summary>Tidspunktet med forskydning, fx 2026-11-25T14:05:00+01:00.</summary>
    public string DateTime { get; set; } = string.Empty;

    public string Date { get; set; } = string.Empty;

    /// <summary>Klokken, fx 14:05.</summary>
    public string Time { get; set; } = string.Empty;

    public string Weekday { get; set; } = string.Empty;
    public int IsoWeek { get; set; }
    public int IsoYear { get; set; }
    public string TimeZone { get; set; } = string.Empty;
    public string UtcOffset { get; set; } = string.Empty;
    public bool IsDaylightSavingTime { get; set; }
}
