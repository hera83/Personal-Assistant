namespace api.Tools.CalendarReading.Dtos;

/// <summary>En aftale, der er oprettet eller rettet. Start og slut er dansk tid (YYYY-MM-DDTHH:mm) eller datoer for en heldagsaftale.</summary>
public class CalendarEventResultDto
{
    public Guid EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool AllDay { get; set; }
    public string Start { get; set; } = string.Empty;
    public string End { get; set; } = string.Empty;
    public string Weekday { get; set; } = string.Empty;
    public string? Location { get; set; }
    public string Recurrence { get; set; } = string.Empty;
    public string? RecurrenceUntil { get; set; }
    public int? ReminderMinutes { get; set; }
}
