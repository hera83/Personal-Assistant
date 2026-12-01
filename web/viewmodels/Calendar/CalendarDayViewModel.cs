namespace web.ViewModels.Calendar;

public class CalendarDayViewModel
{
    public DateOnly Date { get; set; }

    /// <summary>"mandag 7. december".</summary>
    public string Heading { get; set; } = string.Empty;

    /// <summary>"man." og dagen i måneden, til uge og måned.</summary>
    public string ShortDay { get; set; } = string.Empty;

    public int DayOfMonth { get; set; }
    public bool IsToday { get; set; }

    /// <summary>"I dag" eller "I morgen", ellers null.</summary>
    public string? RelativeText { get; set; }

    /// <summary>Falsk for dagene fra måneden før og efter i månedsvisningen.</summary>
    public bool InMonth { get; set; } = true;

    public List<CalendarEventItemViewModel> Events { get; set; } = [];
}
