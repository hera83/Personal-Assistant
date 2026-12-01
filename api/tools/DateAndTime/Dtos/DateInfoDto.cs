namespace api.Tools.DateAndTime.Dtos;

public class DateInfoDto
{
    public string Date { get; set; } = string.Empty;
    public string Weekday { get; set; } = string.Empty;
    public int IsoWeek { get; set; }
    public int IsoYear { get; set; }
    public int DayOfYear { get; set; }
    public bool IsWeekend { get; set; }

    /// <summary>Helligdagen eller fridagen på datoen, eller null.</summary>
    public string? Holiday { get; set; }

    public bool IsPublicHoliday { get; set; }
}
