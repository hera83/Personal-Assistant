namespace api.Dtos.Calendar;

/// <summary>En aftale (serien). Tiderne er UTC og datoerne dansk tid.</summary>
public class CalendarEventItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Location { get; set; }
    public bool IsAllDay { get; set; }
    public DateTime? StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    /// <summary>None, Daily, Weekly, Monthly eller Yearly.</summary>
    public string Recurrence { get; set; } = string.Empty;

    public DateOnly? RecurrenceUntil { get; set; }
    public List<DateOnly> CancelledDates { get; set; } = [];
    public int? ReminderMinutes { get; set; }

    /// <summary>User (oprettet på siden) eller Assistant (oprettet af assistenten).</summary>
    public string Source { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
