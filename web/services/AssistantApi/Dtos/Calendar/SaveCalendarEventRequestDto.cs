namespace web.Services.AssistantApi.Dtos.Calendar;

/// <summary>Opret eller ret en aftale. Tiderne i UTC, datoerne for en heldagsaftale (sidste dag med) og ingen påmindelse for en heldagsaftale.</summary>
public class SaveCalendarEventRequestDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Location { get; set; }
    public bool IsAllDay { get; set; }
    public DateTime? StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string Recurrence { get; set; } = "None";
    public DateOnly? RecurrenceUntil { get; set; }
    public int? ReminderMinutes { get; set; }
}
