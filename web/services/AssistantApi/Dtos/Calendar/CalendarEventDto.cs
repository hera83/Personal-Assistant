namespace web.Services.AssistantApi.Dtos.Calendar;

/// <summary>En aftale (hele serien) fra api. En aftale med klokkeslæt har StartsAt og EndsAt (UTC), en heldagsaftale StartDate og EndDate (sidste dag).</summary>
public class CalendarEventDto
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
    public string Recurrence { get; set; } = string.Empty;
    public DateOnly? RecurrenceUntil { get; set; }
    public List<DateOnly> CancelledDates { get; set; } = [];
    public int? ReminderMinutes { get; set; }
    public string Source { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
