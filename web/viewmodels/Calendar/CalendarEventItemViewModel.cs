namespace web.ViewModels.Calendar;

/// <summary>En aftale på en dag i kalenderen. Tiderne er lokal tid.</summary>
public class CalendarEventItemViewModel
{
    public Guid EventId { get; set; }
    public string Title { get; set; } = string.Empty;

    /// <summary>"09.00-10.00", "Hele dagen", "Fra 22.00" eller "Til 01.00".</summary>
    public string TimeText { get; set; } = string.Empty;

    /// <summary>Starten ("09.00") på den dag, aftalen begynder, til månedsvisningen. null for heldagsaftaler og de næste dage.</summary>
    public string? StartText { get; set; }

    public string? Location { get; set; }
    public bool IsAllDay { get; set; }

    /// <summary>Dagen, forekomsten begynder (til Ret og aflysning af én gang).</summary>
    public DateOnly Date { get; set; }

    public string? RecurrenceText { get; set; }
    public bool FromAssistant { get; set; }
    public bool HasReminder { get; set; }
}
