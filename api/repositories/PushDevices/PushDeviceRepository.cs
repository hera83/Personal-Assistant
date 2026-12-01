using api.Data;
using api.Repositories.PushDevices.Dtos;
using api.Repositories.PushDevices.Interfaces;
using api.Repositories.PushDevices.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.PushDevices;

/// <summary>Push-abonnementerne pr. enhed (step 19). Bruger-ejede. Adressen og nøglerne forlader kun repositoriet til at sende push.</summary>
public class PushDeviceRepository(ApiDbContext dbContext) : IPushDeviceRepository
{
    public async Task<PushDeviceDto> RegisterAsync(Guid userId, RegisterPushDeviceDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.PushDevices.FirstOrDefaultAsync(x => x.Endpoint == dto.Endpoint, cancellationToken);
        if (entity is null)
        {
            entity = dto.ToEntity(userId);
            dbContext.PushDevices.Add(entity);
        }
        else
        {
            entity.UserId = userId;
            entity.P256dh = dto.P256dh;
            entity.Auth = dto.Auth;
            entity.Name = dto.Name;
            entity.FailureCount = 0;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<List<PushDeviceDto>> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var devices = await dbContext.PushDevices.AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.CreatedAt)
            .Select(PushDeviceMapper.ListColumnsExpression)
            .ToListAsync(cancellationToken);
        return [.. devices.Select(x => x.ToDto())];
    }

    public Task<List<PushTargetDto>> GetTargetsAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.PushDevices.AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.CreatedAt)
            .Select(PushDeviceMapper.ToTargetDtoExpression)
            .ToListAsync(cancellationToken);

    public async Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.PushDevices.Where(x => x.UserId == userId && x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<bool> DeleteByEndpointAsync(Guid userId, string endpoint, CancellationToken cancellationToken = default) =>
        await dbContext.PushDevices.Where(x => x.UserId == userId && x.Endpoint == endpoint).ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<bool> DeleteExpiredAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.PushDevices.Where(x => x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    public Task RecordResultAsync(Guid id, bool ok, DateTime at, CancellationToken cancellationToken = default) =>
        ok
            ? dbContext.PushDevices.Where(x => x.Id == id).ExecuteUpdateAsync(x => x
                .SetProperty(d => d.LastSuccessAt, at).SetProperty(d => d.FailureCount, 0).SetProperty(d => d.UpdatedAt, at), cancellationToken)
            : dbContext.PushDevices.Where(x => x.Id == id).ExecuteUpdateAsync(x => x
                .SetProperty(d => d.LastFailureAt, at).SetProperty(d => d.FailureCount, d => d.FailureCount + 1).SetProperty(d => d.UpdatedAt, at), cancellationToken);

    public Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.PushDevices.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}
