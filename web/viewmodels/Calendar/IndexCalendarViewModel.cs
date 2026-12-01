namespace web.ViewModels.Calendar;

/// <summary>Siden Kalender med visningerne dag, uge, maaned og dagsorden.</summary>
public class IndexCalendarViewModel
{
    public string View { get; set; } = "uge";

    /// <summary>Den valgte dag som yyyy-MM-dd.</summary>
    public string DateText { get; set; } = string.Empty;

    public string TodayText { get; set; } = string.Empty;
    public string PreviousText { get; set; } = string.Empty;
    public string NextText { get; set; } = string.Empty;
    public string PeriodTitle { get; set; } = string.Empty;
    public List<OptionViewModel> Views { get; set; } = [];
    public List<CalendarDayViewModel> Days { get; set; } = [];

    /// <summary>Navnene på ugedagene i månedsvisningen.</summary>
    public List<string> WeekdayNames { get; set; } = [];

    /// <summary>Så mange aftaler vises pr. dag i månedsvisningen. Resten står som "+N flere".</summary>
    public int MonthDayEvents { get; set; }

    public bool HasEvents => Days.Any(x => x.Events.Count > 0);
    public string? Message { get; set; }
    public string? Error { get; set; }
}
