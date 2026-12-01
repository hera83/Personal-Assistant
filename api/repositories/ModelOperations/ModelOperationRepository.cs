using api.Data;
using api.Data.Models;
using api.Repositories.ModelOperations.Dtos;
using api.Repositories.ModelOperations.Interfaces;
using api.Repositories.ModelOperations.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.ModelOperations;

public class ModelOperationRepository(ApiDbContext dbContext) : IModelOperationRepository
{
    private static readonly ModelOperationStatus[] Active = [ModelOperationStatus.Queued, ModelOperationStatus.Running];

    public async Task<ModelOperationDto> CreateAsync(CreateModelOperationDto dto, CancellationToken cancellationToken = default)
    {
        var entity = dto.ToEntity();
        dbContext.ModelOperations.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public Task<ModelOperationDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.ModelOperations.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(ModelOperationMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<ModelOperationDto>> GetForServerAsync(Guid aiServerId, int take, CancellationToken cancellationToken = default) =>
        dbContext.ModelOperations.AsNoTracking()
            .Where(x => x.AiServerId == aiServerId)
            .OrderByDescending(x => x.CreatedAt)
            .Take(take)
            .Select(ModelOperationMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<bool> HasActiveAsync(Guid aiServerId, string modelName, CancellationToken cancellationToken = default) =>
        dbContext.ModelOperations.AnyAsync(x => x.AiServerId == aiServerId && x.ModelName == modelName && Active.Contains(x.Status), cancellationToken);

    public Task<bool> HasActiveForServerAsync(Guid aiServerId, CancellationToken cancellationToken = default) =>
        dbContext.ModelOperations.AnyAsync(x => x.AiServerId == aiServerId && Active.Contains(x.Status), cancellationToken);

    public Task<List<ModelOperationDto>> GetQueuedAsync(CancellationToken cancellationToken = default) =>
        dbContext.ModelOperations.AsNoTracking()
            .Where(x => x.Status == ModelOperationStatus.Queued)
            .OrderBy(x => x.CreatedAt)
            .Select(ModelOperationMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<List<Guid>> GetCancelRequestedRunningIdsAsync(CancellationToken cancellationToken = default) =>
        dbContext.ModelOperations.AsNoTracking()
            .Where(x => x.Status == ModelOperationStatus.Running && x.CancelRequested)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

    public async Task<bool> MarkRunningAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.ModelOperations
            .Where(x => x.Id == id && x.Status == ModelOperationStatus.Queued)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, ModelOperationStatus.Running)
                .SetProperty(x => x.StartedAt, DateTime.UtcNow)
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow), cancellationToken) > 0;

    public async Task<bool> UpdateProgressAsync(Guid id, string? statusText, long? completedBytes, long? totalBytes, CancellationToken cancellationToken = default) =>
        await dbContext.ModelOperations
            .Where(x => x.Id == id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.StatusText, statusText != null && statusText.Length > 500 ? statusText.Substring(0, 500) : statusText)
                .SetProperty(x => x.CompletedBytes, completedBytes)
                .SetProperty(x => x.TotalBytes, totalBytes)
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow), cancellationToken) > 0;

    public async Task<bool> FinishAsync(Guid id, ModelOperationStatus status, string? error, CancellationToken cancellationToken = default) =>
        await dbContext.ModelOperations
            .Where(x => x.Id == id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, status)
                .SetProperty(x => x.Error, error != null && error.Length > 2000 ? error.Substring(0, 2000) : error)
                .SetProperty(x => x.FinishedAt, DateTime.UtcNow)
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow), cancellationToken) > 0;

    public async Task<bool> RequestCancelAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.ModelOperations.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null || !Active.Contains(entity.Status))
        {
            return false;
        }

        if (entity.Status == ModelOperationStatus.Queued)
        {
            entity.Status = ModelOperationStatus.Cancelled;
            entity.FinishedAt = DateTime.UtcNow;
        }

        entity.CancelRequested = true;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<int> FailInterruptedAsync(string error, CancellationToken cancellationToken = default) =>
        await dbContext.ModelOperations
            .Where(x => x.Status == ModelOperationStatus.Running)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, ModelOperationStatus.Failed)
                .SetProperty(x => x.Error, error)
                .SetProperty(x => x.FinishedAt, DateTime.UtcNow)
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow), cancellationToken);
}
