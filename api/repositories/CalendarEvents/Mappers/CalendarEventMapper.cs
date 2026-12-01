using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.CalendarEvents.Dtos;

namespace api.Repositories.CalendarEvents.Mappers;

public static class CalendarEventMapper
{
    public static readonly Expression<Func<CalendarEvent, CalendarEventDto>> ToDtoExpression = x => new CalendarEventDto
    {
        Id = x.Id,
        UserId = x.UserId,
        Title = x.Title,
        Description = x.Description,
        Location = x.Location,
        IsAllDay = x.IsAllDay,
        StartsAt = x.StartsAt,
        EndsAt = x.EndsAt,
        StartDate = x.StartDate,
        EndDate = x.EndDate,
        Recurrence = x.Recurrence,
        RecurrenceUntil = x.RecurrenceUntil,
        CancelledDates = x.CancelledDates,
        ReminderMinutes = x.ReminderMinutes,
        Source = x.Source,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<CalendarEvent, CalendarEventDto> CompiledToDto = ToDtoExpression.Compile();

    public static CalendarEventDto ToDto(this CalendarEvent entity) => CompiledToDto(entity);

    public static CalendarEvent ToEntity(this CreateCalendarEventDto dto, Guid userId, TimeZoneInfo zone)
    {
        var entity = new CalendarEvent { UserId = userId, Source = dto.Source };
        Apply(dto, entity, zone);
        return entity;
    }

    public static void ApplyTo(this UpdateCalendarEventDto dto, CalendarEvent entity, TimeZoneInfo zone) => Apply(dto, entity, zone);

    private static void Apply(CalendarEventFieldsDto dto, CalendarEvent entity, TimeZoneInfo zone)
    {
        entity.Title = dto.Title.Trim();
        entity.Description = Clean(dto.Description);
        entity.Location = Clean(dto.Location);
        entity.IsAllDay = dto.IsAllDay;
        entity.StartsAt = dto.IsAllDay ? null : dto.StartsAt;
        entity.EndsAt = dto.IsAllDay ? null : dto.EndsAt;
        entity.StartDate = dto.IsAllDay ? dto.StartDate : null;
        entity.EndDate = dto.IsAllDay ? dto.EndDate : null;
        entity.Recurrence = dto.Recurrence;
        entity.RecurrenceUntil = dto.Recurrence == CalendarRecurrence.None ? null : dto.RecurrenceUntil;
        entity.ReminderMinutes = dto.ReminderMinutes;
        var (start, end) = CalendarSchedule.Range(entity.ToDto(), zone);
        entity.RangeStart = start;
        entity.RangeEnd = end;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().ReplaceLineEndings("\n");
}
