using api.Data.Models;

namespace api.Repositories.CalendarEvents.Dtos;

/// <summary>En aftale (serien) med aflyste datoer.</summary>
public class CalendarEventDto : CalendarEventFieldsDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public List<DateOnly> CancelledDates { get; set; } = [];
    public CalendarEventSource Source { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
