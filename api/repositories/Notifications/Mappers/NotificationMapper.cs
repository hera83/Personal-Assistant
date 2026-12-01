using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.Notifications.Dtos;

namespace api.Repositories.Notifications.Mappers;

public static class NotificationMapper
{
    public static readonly Expression<Func<Notification, NotificationDto>> ToDtoExpression = x => new NotificationDto
    {
        Id = x.Id,
        UserId = x.UserId,
        Audience = x.Audience,
        Kind = x.Kind,
        Title = x.Title,
        Body = x.Body,
        Url = x.Url,
        DedupeKey = x.DedupeKey,
        ReadAt = x.ReadAt,
        DeliveredAt = x.DeliveredAt,
        CreatedAt = x.CreatedAt
    };

    private static readonly Func<Notification, NotificationDto> CompiledToDto = ToDtoExpression.Compile();

    public static NotificationDto ToDto(this Notification entity) => CompiledToDto(entity);

    public static Notification ToEntity(this CreateNotificationDto dto) => new()
    {
        UserId = dto.UserId,
        Audience = dto.Audience,
        Kind = dto.Kind,
        Title = dto.Title,
        Body = dto.Body,
        Url = dto.Url,
        DedupeKey = dto.DedupeKey
    };
}
