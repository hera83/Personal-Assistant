namespace web.ViewModels.Calendar;

/// <summary>Ret aftale: rettelsen gælder hele serien. Fra en dag i kalenderen kan netop den gang aflyses.</summary>
public class EditCalendarViewModel : CalendarFormViewModel
{
    public Guid Id { get; set; }

    /// <summary>Dagen, brugeren klikkede på (dato i adressen), som kan aflyses for en aftale, der gentages.</summary>
    public DateOnly? OccurrenceDate { get; set; }

    public bool IsRecurring { get; set; }

    /// <summary>"Aflyst 14. december og 21. december", eller null.</summary>
    public string? CancelledText { get; set; }

    public bool FromAssistant { get; set; }

    /// <summary>Titlen, som den er gemt (til Start møde og Slet).</summary>
    public string SavedTitle { get; set; } = string.Empty;

    public string? OccurrenceText { get; set; }
}
