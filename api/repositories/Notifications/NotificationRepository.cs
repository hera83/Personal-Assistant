using api.Data;
using api.Repositories.Notifications.Dtos;
using api.Repositories.Notifications.Interfaces;
using api.Repositories.Notifications.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.Notifications;

/// <summary>Notifikationerne (step 19). Bruger-ejede, undtagen dem til alle administratorer, som jobbet deler ud.</summary>
public class NotificationRepository(ApiDbContext dbContext) : INotificationRepository
{
    public async Task<bool> CreateAsync(CreateNotificationDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.DedupeKey is not null && await dbContext.Notifications.AnyAsync(
                x => x.UserId == dto.UserId && x.Audience == dto.Audience && x.DedupeKey == dto.DedupeKey, cancellationToken))
        {
            return false;
        }

        dbContext.Notifications.Add(dto.ToEntity());
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task<List<NotificationDto>> GetForUserAsync(Guid userId, int take, CancellationToken cancellationToken = default) =>
        dbContext.Notifications.AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Take(Math.Clamp(take, 1, 200))
            .Select(NotificationMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Notifications.CountAsync(x => x.UserId == userId && x.ReadAt == null, cancellationToken);

    public async Task<NotificationDto?> MarkReadAsync(Guid userId, Guid id, DateTime readAt, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Notifications.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        entity.ReadAt ??= readAt;
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public Task<int> MarkAllReadAsync(Guid userId, DateTime readAt, CancellationToken cancellationToken = default) =>
        dbContext.Notifications
            .Where(x => x.UserId == userId && x.ReadAt == null)
            .ExecuteUpdateAsync(x => x.SetProperty(n => n.ReadAt, readAt).SetProperty(n => n.UpdatedAt, readAt), cancellationToken);

    public Task<List<NotificationDto>> GetUndeliveredAsync(int take, CancellationToken cancellationToken = default) =>
        dbContext.Notifications.AsNoTracking()
            .Where(x => x.DeliveredAt == null)
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Take(Math.Clamp(take, 1, 500))
            .Select(NotificationMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public async Task<bool> SetDeliveredAsync(Guid id, DateTime deliveredAt, CancellationToken cancellationToken = default) =>
        await dbContext.Notifications
            .Where(x => x.Id == id)
            .ExecuteUpdateAsync(x => x.SetProperty(n => n.DeliveredAt, deliveredAt).SetProperty(n => n.UpdatedAt, deliveredAt), cancellationToken) > 0;

    public Task<int> DeleteOlderThanAsync(DateTime before, CancellationToken cancellationToken = default) =>
        dbContext.Notifications.Where(x => x.CreatedAt < before).ExecuteDeleteAsync(cancellationToken);

    public Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Notifications.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}
