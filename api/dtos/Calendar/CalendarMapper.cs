using api.Data.Models;
using api.Repositories.CalendarEvents.Dtos;

namespace api.Dtos.Calendar;

public static class CalendarMapper
{
    public static T Fill<T>(this CalendarEventDto calendarEvent, T target) where T : CalendarEventItemDto
    {
        target.Id = calendarEvent.Id;
        target.Title = calendarEvent.Title;
        target.Description = calendarEvent.Description;
        target.Location = calendarEvent.Location;
        target.IsAllDay = calendarEvent.IsAllDay;
        target.StartsAt = calendarEvent.StartsAt;
        target.EndsAt = calendarEvent.EndsAt;
        target.StartDate = calendarEvent.StartDate;
        target.EndDate = calendarEvent.EndDate;
        target.Recurrence = calendarEvent.Recurrence.ToString();
        target.RecurrenceUntil = calendarEvent.RecurrenceUntil;
        target.CancelledDates = [.. calendarEvent.CancelledDates.Order()];
        target.ReminderMinutes = calendarEvent.ReminderMinutes;
        target.Source = calendarEvent.Source.ToString();
        target.CreatedAt = calendarEvent.CreatedAt;
        target.UpdatedAt = calendarEvent.UpdatedAt;
        return target;
    }

    public static GetOccurrencesCalendarResponseDto ToGetOccurrencesCalendarResponseDto(this CalendarOccurrenceDto occurrence) => new()
    {
        EventId = occurrence.EventId,
        Title = occurrence.Title,
        Description = occurrence.Description,
        Location = occurrence.Location,
        IsAllDay = occurrence.IsAllDay,
        StartsAt = occurrence.StartsAt,
        EndsAt = occurrence.EndsAt,
        Date = occurrence.Date,
        LastDate = occurrence.LastDate,
        Recurrence = occurrence.Recurrence.ToString(),
        ReminderMinutes = occurrence.ReminderMinutes,
        Source = occurrence.Source.ToString()
    };

    public static CreateCalendarEventDto ToCreateCalendarEventDto(this CreateCalendarRequestDto request) =>
        Fill(request, new CreateCalendarEventDto { Source = CalendarEventSource.User });

    public static UpdateCalendarEventDto ToUpdateCalendarEventDto(this UpdateCalendarRequestDto request) => Fill(request, new UpdateCalendarEventDto());

    /// <summary>Et tidspunkt uden tidszone regnes som UTC.</summary>
    public static DateTime Utc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private static T Fill<T>(CalendarEventRequestDto request, T target) where T : CalendarEventFieldsDto
    {
        target.Title = request.Title.Trim();
        target.Description = request.Description;
        target.Location = request.Location;
        target.IsAllDay = request.IsAllDay;
        target.StartsAt = request.StartsAt is { } startsAt ? Utc(startsAt) : null;
        target.EndsAt = request.EndsAt is { } endsAt ? Utc(endsAt) : null;
        target.StartDate = request.StartDate;
        target.EndDate = request.EndDate;
        target.Recurrence = string.IsNullOrEmpty(request.Recurrence) ? CalendarRecurrence.None : Enum.Parse<CalendarRecurrence>(request.Recurrence);
        target.RecurrenceUntil = request.RecurrenceUntil;
        target.ReminderMinutes = request.ReminderMinutes;
        return target;
    }
}
