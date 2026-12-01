using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.Reminders.Dtos;

namespace api.Repositories.Reminders.Mappers;

public static class ReminderMapper
{
    public static readonly Expression<Func<Reminder, ReminderDto>> ToDtoExpression = x => new ReminderDto
    {
        Id = x.Id,
        UserId = x.UserId,
        Text = x.Text,
        DueAt = x.DueAt,
        StartsAt = x.StartsAt,
        Recurrence = x.Recurrence,
        Status = x.Status,
        LastFiredAt = x.LastFiredAt,
        Source = x.Source,
        CreatedAt = x.CreatedAt
    };

    private static readonly Func<Reminder, ReminderDto> CompiledToDto = ToDtoExpression.Compile();

    public static ReminderDto ToDto(this Reminder entity) => CompiledToDto(entity);

    public static Reminder ToEntity(this CreateReminderDto dto, Guid userId) => new()
    {
        UserId = userId,
        Text = dto.Text,
        DueAt = dto.DueAt,
        StartsAt = dto.DueAt,
        Recurrence = dto.Recurrence,
        Status = ReminderStatus.Active,
        Source = dto.Source
    };

    public static void ApplyTo(this UpdateReminderDto dto, Reminder entity)
    {
        entity.Text = dto.Text;
        entity.DueAt = dto.DueAt;
        entity.StartsAt = dto.DueAt;
        entity.Recurrence = dto.Recurrence;
        entity.Status = ReminderStatus.Active;
    }
}
