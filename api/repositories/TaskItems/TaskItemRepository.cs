using api.Data;
using api.Data.Models;
using api.Repositories.TaskItems.Dtos;
using api.Repositories.TaskItems.Interfaces;
using api.Repositories.TaskItems.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.TaskItems;

/// <summary>Opgaverne (step 16). En selvstændig tabel, så opgaver i step 18 også kan høre til projekter.</summary>
public class TaskItemRepository(ApiDbContext dbContext) : ITaskItemRepository
{
    public Task<List<TaskItemDto>> GetForMeetingAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default) =>
        dbContext.TaskItems.AsNoTracking()
            // Forslag fra mødet, der ikke er bekræftet, hører ikke til mødets opgaver (step 17).
            .Where(x => x.UserId == userId && x.MeetingId == meetingId && (x.LiveStatus == null || x.LiveStatus == LiveSuggestionStatus.Confirmed))
            .OrderBy(x => x.MeetingReportId == null).ThenBy(x => x.Ordinal).ThenBy(x => x.CreatedAt)
            .Select(TaskItemMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<List<TaskItemDto>> GetForProjectAsync(Guid userId, Guid projectId, CancellationToken cancellationToken = default) =>
        dbContext.TaskItems.AsNoTracking()
            // Projektets egne opgaver og opgaverne fra projektets møder. Forslag, der ikke er bekræftet, er ikke opgaver (step 17).
            .Where(x => x.UserId == userId && (x.LiveStatus == null || x.LiveStatus == LiveSuggestionStatus.Confirmed) &&
                        (x.ProjectId == projectId || dbContext.Meetings.Any(m => m.Id == x.MeetingId && m.ProjectId == projectId)))
            .OrderBy(x => x.IsDone).ThenBy(x => x.DueDate == null).ThenBy(x => x.DueDate).ThenBy(x => x.CreatedAt)
            .Select(TaskItemMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<List<TaskItemDto>> GetOpenAsync(Guid userId, int take, CancellationToken cancellationToken = default) =>
        dbContext.TaskItems.AsNoTracking()
            .Where(x => x.UserId == userId && !x.IsDone && (x.LiveStatus == null || x.LiveStatus == LiveSuggestionStatus.Confirmed))
            .OrderBy(x => x.DueDate == null).ThenBy(x => x.DueDate).ThenByDescending(x => x.CreatedAt)
            .Take(Math.Clamp(take, 1, 200))
            .Select(TaskItemMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<List<DueTaskItemDto>> GetDueOnAsync(DateOnly dueDate, CancellationToken cancellationToken = default) =>
        dbContext.TaskItems.AsNoTracking()
            .Where(x => !x.IsDone && x.DueDate == dueDate && (x.LiveStatus == null || x.LiveStatus == LiveSuggestionStatus.Confirmed))
            .OrderBy(x => x.CreatedAt)
            .Select(x => new DueTaskItemDto
            {
                Id = x.Id,
                UserId = x.UserId,
                Title = x.Title,
                DueDate = dueDate,
                MeetingId = x.MeetingId,
                ProjectId = x.ProjectId ?? dbContext.Meetings.Where(m => m.Id == x.MeetingId).Select(m => m.ProjectId).FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

    public async Task<Dictionary<Guid, int>> CountOpenByProjectAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var rows = await dbContext.TaskItems.AsNoTracking()
            .Where(x => x.UserId == userId && !x.IsDone && (x.LiveStatus == null || x.LiveStatus == LiveSuggestionStatus.Confirmed))
            .Select(x => x.ProjectId ?? dbContext.Meetings.Where(m => m.Id == x.MeetingId).Select(m => m.ProjectId).FirstOrDefault())
            .Where(x => x != null)
            .ToListAsync(cancellationToken);
        return rows.GroupBy(x => x!.Value).ToDictionary(x => x.Key, x => x.Count());
    }

    public Task<TaskItemDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        dbContext.TaskItems.AsNoTracking()
            .Where(x => x.UserId == userId && x.Id == id)
            .Select(TaskItemMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<TaskItemDto> CreateAsync(Guid userId, CreateTaskItemDto dto, CancellationToken cancellationToken = default)
    {
        var last = await dbContext.TaskItems
            .Where(x => x.UserId == userId && x.MeetingId == dto.MeetingId && x.MeetingReportId == dto.MeetingReportId)
            .MaxAsync(x => (int?)x.Ordinal, cancellationToken);
        var entity = dto.ToEntity(userId, (last ?? -1) + 1);
        dbContext.TaskItems.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task ReplaceForReportAsync(Guid userId, Guid meetingId, Guid reportId, IReadOnlyList<CreateTaskItemDto> tasks,
        CancellationToken cancellationToken = default)
    {
        var old = await dbContext.TaskItems.Where(x => x.UserId == userId && x.MeetingReportId == reportId).ToListAsync(cancellationToken);

        // Forslag fra mødet, som brugeren har bekræftet eller afvist, bliver (step 17). De bekræftede står først.
        var kept = old.Where(x => x.LiveStatus is LiveSuggestionStatus.Confirmed or LiveSuggestionStatus.Rejected).ToList();
        dbContext.TaskItems.RemoveRange(old.Except(kept));
        var confirmed = kept.Where(x => x.LiveStatus == LiveSuggestionStatus.Confirmed).OrderBy(x => x.Ordinal).ToList();
        for (var i = 0; i < confirmed.Count; i++)
        {
            confirmed[i].Ordinal = i;
        }

        dbContext.TaskItems.AddRange(tasks.Select((task, index) =>
        {
            task.MeetingId = meetingId;
            task.MeetingReportId = reportId;
            task.LiveStatus = null;
            return task.ToEntity(userId, confirmed.Count + index);
        }));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<List<TaskItemDto>> GetLiveForMeetingAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default) =>
        dbContext.TaskItems.AsNoTracking()
            .Where(x => x.UserId == userId && x.MeetingId == meetingId && x.LiveStatus != null)
            .OrderBy(x => x.Ordinal).ThenBy(x => x.CreatedAt)
            .Select(TaskItemMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public async Task<List<TaskItemDto>> AddLiveAsync(Guid userId, Guid meetingId, Guid reportId, IReadOnlyList<CreateTaskItemDto> tasks,
        CancellationToken cancellationToken = default)
    {
        if (tasks.Count == 0)
        {
            return [];
        }

        var last = await dbContext.TaskItems.Where(x => x.UserId == userId && x.MeetingReportId == reportId).MaxAsync(x => (int?)x.Ordinal, cancellationToken) ?? -1;
        var entities = tasks.Select((task, index) =>
        {
            task.MeetingId = meetingId;
            task.MeetingReportId = reportId;
            task.LiveStatus = LiveSuggestionStatus.Suggested;
            return task.ToEntity(userId, last + 1 + index);
        }).ToList();
        dbContext.TaskItems.AddRange(entities);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entities.Select(x => x.ToDto()).ToList();
    }

    public async Task<TaskItemDto?> UpdateLiveAsync(Guid userId, Guid id, LiveSuggestionStatus status, UpdateTaskItemDto? edit,
        CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.TaskItems.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id && x.LiveStatus != null, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        entity.LiveStatus = status;
        if (edit is not null)
        {
            edit.ApplyTo(entity);
        }

        if (status == LiveSuggestionStatus.Confirmed)
        {
            // Et bekræftet forslag er besluttet (step 17).
            entity.Origin = MeetingItemOrigin.Decided;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<TaskItemDto?> UpdateAsync(Guid userId, Guid id, UpdateTaskItemDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.TaskItems.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<TaskItemDto?> SetDoneAsync(Guid userId, Guid id, bool done, DateTime now, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.TaskItems.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        if (entity.IsDone != done)
        {
            entity.IsDone = done;
            entity.DoneAt = done ? now : null;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return entity.ToDto();
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.TaskItems.Where(x => x.UserId == userId && x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    public Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.TaskItems.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}
