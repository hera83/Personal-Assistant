namespace web.Services.AssistantApi.Dtos.Calendar;

/// <summary>
/// Én forekomst af en aftale fra api. Tiderne er UTC, og datoerne er dansk tid (Date er dagen, den begynder, og den dag, en gentaget aftale
/// aflyses på, og LastDate er den sidste dag). Recurrence er None, Daily, Weekly, Monthly eller Yearly, og Source User eller Assistant.
/// </summary>
public class CalendarOccurrenceDto
{
    public Guid EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Location { get; set; }
    public bool IsAllDay { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public DateOnly Date { get; set; }
    public DateOnly LastDate { get; set; }
    public string Recurrence { get; set; } = string.Empty;
    public int? ReminderMinutes { get; set; }
    public string Source { get; set; } = string.Empty;
}
