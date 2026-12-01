namespace api.Tools.DateAndTime.Dtos;

public class DaysBetweenDto
{
    public string StartDate { get; set; } = string.Empty;
    public string EndDate { get; set; } = string.Empty;

    /// <summary>Dage fra startdatoen til slutdatoen (slutdatoen tælles ikke med). Negativt, når slutdatoen ligger før.</summary>
    public int Days { get; set; }

    public decimal Weeks { get; set; }

    /// <summary>Mandag-fredag uden officielle helligdage i samme interval.</summary>
    public int WorkingDays { get; set; }
}
