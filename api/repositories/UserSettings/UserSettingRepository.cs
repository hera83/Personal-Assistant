using api.Data;
using api.Repositories.UserSettings.Dtos;
using api.Repositories.UserSettings.Interfaces;
using api.Repositories.UserSettings.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.UserSettings;

public class UserSettingRepository(ApiDbContext dbContext) : IUserSettingRepository
{
    public async Task<UserSettingDto> GetAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.UserSettings.AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(UserSettingMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken)
        ?? UserSettingMapper.Defaults(userId);

    public async Task<UserSettingDto> SaveAsync(Guid userId, SaveUserSettingDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.UserSettings.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        if (entity is null)
        {
            entity = dto.ToEntity(userId);
            dbContext.UserSettings.Add(entity);
        }
        else
        {
            dto.ApplyTo(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.UserSettings.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}
