using api.Data;
using api.Data.Models;
using api.Repositories.Deliverables.Dtos;
using api.Repositories.Deliverables.Interfaces;
using api.Repositories.Deliverables.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.Deliverables;

/// <summary>Leverancerne (step 16). Selve filen gemmes af dokumenternes repository og ligger i dokumenterne.</summary>
public class DeliverableRepository(ApiDbContext dbContext) : IDeliverableRepository
{
    public async Task<DeliverableDto> CreateAsync(Guid userId, CreateDeliverableDto dto, CancellationToken cancellationToken = default)
    {
        var entity = dto.ToEntity(userId);
        dbContext.Deliverables.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(userId, entity.Id, cancellationToken))!;
    }

    public Task<DeliverableDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Deliverables.AsNoTracking()
            .Where(x => x.UserId == userId && x.Id == id)
            .Select(DeliverableMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<DeliverableDto>> GetAllAsync(Guid userId, Guid? meetingId, CancellationToken cancellationToken = default) =>
        dbContext.Deliverables.AsNoTracking()
            .Where(x => x.UserId == userId && (meetingId == null || x.MeetingId == meetingId))
            .OrderByDescending(x => x.CreatedAt)
            .Select(DeliverableMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<List<DeliverableDto>> GetForProjectAsync(Guid userId, Guid projectId, CancellationToken cancellationToken = default) =>
        dbContext.Deliverables.AsNoTracking()
            // En leverance hører til projektet gennem det møde eller den samtale, den er lavet ud fra (step 18).
            .Where(x => x.UserId == userId &&
                        (dbContext.Meetings.Any(m => m.Id == x.MeetingId && m.ProjectId == projectId) ||
                         dbContext.ConversationProjects.Any(c => c.ConversationId == x.ConversationId && c.ProjectId == projectId)))
            .OrderByDescending(x => x.CreatedAt)
            .Select(DeliverableMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<QueuedDeliverableDto?> GetNextQueuedAsync(CancellationToken cancellationToken = default) =>
        dbContext.Deliverables.AsNoTracking()
            .Where(x => x.Status == DeliverableStatus.Queued)
            .OrderBy(x => x.UpdatedAt)
            .Select(x => new QueuedDeliverableDto { Id = x.Id, UserId = x.UserId })
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> SetStatusAsync(Guid userId, Guid id, DeliverableStatus status, string? error, CancellationToken cancellationToken = default) =>
        await dbContext.Deliverables.Where(x => x.UserId == userId && x.Id == id)
            .ExecuteUpdateAsync(x => x
                .SetProperty(d => d.Status, status)
                .SetProperty(d => d.Error, error)
                .SetProperty(d => d.UpdatedAt, DateTime.UtcNow), cancellationToken) > 0;

    public async Task<bool> CompleteAsync(Guid userId, Guid id, Guid fileId, string fileName, string model, DateTime completedAt,
        CancellationToken cancellationToken = default) =>
        await dbContext.Deliverables.Where(x => x.UserId == userId && x.Id == id)
            .ExecuteUpdateAsync(x => x
                .SetProperty(d => d.Status, DeliverableStatus.Ready)
                .SetProperty(d => d.FileId, fileId)
                .SetProperty(d => d.FileName, fileName)
                .SetProperty(d => d.Model, model)
                .SetProperty(d => d.Error, (string?)null)
                .SetProperty(d => d.CompletedAt, completedAt)
                .SetProperty(d => d.UpdatedAt, DateTime.UtcNow), cancellationToken) > 0;

    public Task<int> ResetGeneratingAsync(CancellationToken cancellationToken = default) =>
        dbContext.Deliverables.Where(x => x.Status == DeliverableStatus.Generating)
            .ExecuteUpdateAsync(x => x.SetProperty(d => d.Status, DeliverableStatus.Queued), cancellationToken);

    public Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Deliverables.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}
