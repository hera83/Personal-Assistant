using api.Data;
using api.Data.Models;
using api.Repositories.Reminders.Dtos;
using api.Repositories.Reminders.Interfaces;
using api.Repositories.Reminders.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.Reminders;

/// <summary>Påmindelserne (step 19). Bruger-ejede. Metoderne til jobbet virker på tværs af brugere.</summary>
public class ReminderRepository(ApiDbContext dbContext) : IReminderRepository
{
    /// <summary>Så mange færdige påmindelser vises på listen.</summary>
    private const int DoneOnList = 50;

    public async Task<List<ReminderDto>> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var active = await dbContext.Reminders.AsNoTracking()
            .Where(x => x.UserId == userId && x.Status == ReminderStatus.Active)
            .OrderBy(x => x.DueAt)
            .Select(ReminderMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);
        var done = await dbContext.Reminders.AsNoTracking()
            .Where(x => x.UserId == userId && x.Status == ReminderStatus.Done)
            .OrderByDescending(x => x.LastFiredAt).ThenByDescending(x => x.DueAt)
            .Take(DoneOnList)
            .Select(ReminderMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);
        return [.. active, .. done];
    }

    public Task<ReminderDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Reminders.AsNoTracking()
            .Where(x => x.UserId == userId && x.Id == id)
            .Select(ReminderMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<ReminderDto> CreateAsync(Guid userId, CreateReminderDto dto, CancellationToken cancellationToken = default)
    {
        var entity = dto.ToEntity(userId);
        dbContext.Reminders.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<ReminderDto?> UpdateAsync(Guid userId, Guid id, UpdateReminderDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Reminders.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<ReminderDto?> SnoozeAsync(Guid userId, Guid id, DateTime dueAt, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Reminders.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        entity.DueAt = dueAt;
        entity.Status = ReminderStatus.Active;
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Reminders.Where(x => x.UserId == userId && x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    public Task<List<ReminderDto>> GetDueAsync(DateTime now, int take, CancellationToken cancellationToken = default) =>
        dbContext.Reminders.AsNoTracking()
            .Where(x => x.Status == ReminderStatus.Active && x.DueAt <= now)
            .OrderBy(x => x.DueAt)
            .Take(Math.Clamp(take, 1, 500))
            .Select(ReminderMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public async Task<bool> MarkFiredAsync(Guid id, DateTime firedAt, DateTime? nextDueAt, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Reminders.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        entity.LastFiredAt = firedAt;
        if (nextDueAt is { } next)
        {
            entity.DueAt = next;
        }
        else
        {
            entity.Status = ReminderStatus.Done;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task<int> DeleteDoneBeforeAsync(DateTime before, CancellationToken cancellationToken = default) =>
        dbContext.Reminders.Where(x => x.Status == ReminderStatus.Done && (x.LastFiredAt ?? x.DueAt) < before).ExecuteDeleteAsync(cancellationToken);

    public Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Reminders.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}
