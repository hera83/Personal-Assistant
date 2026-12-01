using api.Data;
using api.Repositories.AiServerModels.Dtos;
using api.Repositories.AiServerModels.Interfaces;
using api.Repositories.AiServerModels.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.AiServerModels;

public class AiServerModelRepository(ApiDbContext dbContext) : IAiServerModelRepository
{
    public Task<List<AiServerModelDto>> GetForServerAsync(Guid aiServerId, CancellationToken cancellationToken = default) =>
        dbContext.AiServerModels.AsNoTracking()
            .Where(x => x.AiServerId == aiServerId)
            .OrderBy(x => x.Name)
            .Select(AiServerModelMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<List<AiServerModelDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        dbContext.AiServerModels.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(AiServerModelMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<AiServerModelDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.AiServerModels.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(AiServerModelMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<AiServerModelDto?> FindAsync(Guid aiServerId, string name, CancellationToken cancellationToken = default) =>
        dbContext.AiServerModels.AsNoTracking()
            .Where(x => x.AiServerId == aiServerId && x.Name == name)
            .Select(AiServerModelMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<AiServerModelDto?> CreateAsync(CreateAiServerModelDto dto, CancellationToken cancellationToken = default)
    {
        if (await dbContext.AiServerModels.AnyAsync(x => x.AiServerId == dto.AiServerId && x.Name == dto.Name.Trim(), cancellationToken))
        {
            return null;
        }

        var entity = dto.ToEntity();
        dbContext.AiServerModels.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<AiServerModelDto?> UpdateAsync(Guid id, UpdateAiServerModelDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.AiServerModels.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<AiServerModelDto?> UpdateMetadataAsync(Guid id, UpdateAiServerModelMetadataDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.AiServerModels.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<bool> SaveMeasurementAsync(Guid id, long vramBytes, int contextLength, CancellationToken cancellationToken = default) =>
        await dbContext.AiServerModels
            .Where(x => x.Id == id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.MeasuredVramBytes, vramBytes)
                .SetProperty(x => x.MeasuredContextLength, contextLength)
                .SetProperty(x => x.MeasuredAt, DateTime.UtcNow)
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow), cancellationToken) > 0;

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.AiServerModels.Where(x => x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
}
