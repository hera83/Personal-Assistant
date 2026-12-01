using api.Data.Models;

namespace api.Repositories.CalendarEvents.Dtos;

/// <summary>
/// Felterne i en aftale. En aftale med klokkeslæt har StartsAt og EndsAt (UTC), en heldagsaftale StartDate og EndDate (sidste dag, med).
/// Reglerne står i CalendarEventRules.
/// </summary>
public abstract class CalendarEventFieldsDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Location { get; set; }
    public bool IsAllDay { get; set; }
    public DateTime? StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public CalendarRecurrence Recurrence { get; set; }
    public DateOnly? RecurrenceUntil { get; set; }
    public int? ReminderMinutes { get; set; }
}
