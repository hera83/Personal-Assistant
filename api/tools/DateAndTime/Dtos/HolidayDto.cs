namespace api.Tools.DateAndTime.Dtos;

public class HolidayDto
{
    /// <summary>Datoen (yyyy-MM-dd).</summary>
    public string Date { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
    public string Weekday { get; set; } = string.Empty;

    /// <summary>En officiel helligdag. Ellers en fridag efter tradition eller overenskomst (grundlovsdag, juleaftensdag og nytårsaftensdag).</summary>
    public bool IsPublicHoliday { get; set; }
}
