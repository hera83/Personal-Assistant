using api.Data.Models;

namespace api.Repositories.CalendarEvents.Dtos;

/// <summary>Én forekomst af en aftale. Tiderne er UTC, og datoerne er dansk tid. En heldagsaftale begynder og slutter kl. 00.00 dansk tid.</summary>
public class CalendarOccurrenceDto
{
    public Guid EventId { get; set; }
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Location { get; set; }
    public bool IsAllDay { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }

    /// <summary>Dagen, forekomsten begynder (dansk tid). En gentaget aftale aflyses på den dato.</summary>
    public DateOnly Date { get; set; }

    /// <summary>Dagen, forekomsten slutter (dansk tid, med).</summary>
    public DateOnly LastDate { get; set; }

    public CalendarRecurrence Recurrence { get; set; }
    public int? ReminderMinutes { get; set; }
    public CalendarEventSource Source { get; set; }
}
