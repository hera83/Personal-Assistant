using api.Data;
using api.Data.Models;
using api.Repositories.NotificationSettings.Dtos;
using api.Repositories.NotificationSettings.Interfaces;
using api.Repositories.NotificationSettings.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.NotificationSettings;

/// <summary>Brugernes valg for notifikationer (step 19): push pr. type og stille timer. Én række pr. bruger. Bruger-ejet.</summary>
public class NotificationSettingRepository(ApiDbContext dbContext) : INotificationSettingRepository
{
    public async Task<NotificationSettingDto> GetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.NotificationSettings.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        return entity?.ToDto() ?? new NotificationSettingDto();
    }

    public async Task<NotificationSettingDto> SaveAsync(Guid userId, SaveNotificationSettingDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.NotificationSettings.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        if (entity is null)
        {
            entity = new NotificationSetting { UserId = userId };
            dbContext.NotificationSettings.Add(entity);
        }

        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.NotificationSettings.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}
