using api.Data.Models;

namespace api.Repositories.CalendarEvents.Dtos;

public class CreateCalendarEventDto : CalendarEventFieldsDto
{
    public CalendarEventSource Source { get; set; }
}
