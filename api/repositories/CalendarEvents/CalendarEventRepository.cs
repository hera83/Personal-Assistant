using api.Data;
using api.Data.Models;
using api.Repositories.CalendarEvents.Dtos;
using api.Repositories.CalendarEvents.Interfaces;
using api.Repositories.CalendarEvents.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.CalendarEvents;

public class CalendarEventRepository(ApiDbContext dbContext, TimeProvider time) : ICalendarEventRepository
{
    /// <summary>Dansk tid: serverens tidszone (Europe/Copenhagen i Docker).</summary>
    private TimeZoneInfo Zone => time.LocalTimeZone;

    public Task<CalendarEventDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        dbContext.CalendarEvents.AsNoTracking()
            .Where(x => x.UserId == userId && x.Id == id)
            .Select(CalendarEventMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<List<CalendarOccurrenceDto>> GetOccurrencesAsync(Guid userId, DateTime fromUtc, DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var series = await dbContext.CalendarEvents.AsNoTracking()
            .Where(x => x.UserId == userId && x.RangeStart < toUtc && (x.RangeEnd == null || x.RangeEnd > fromUtc))
            .Select(CalendarEventMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);
        return series.SelectMany(x => CalendarSchedule.Occurrences(x, fromUtc, toUtc, Zone))
            .OrderBy(x => x.StartsAt)
            .ThenBy(x => x.Title, StringComparer.Ordinal)
            .ToList();
    }

    public async Task<CalendarEventDto> CreateAsync(Guid userId, CreateCalendarEventDto dto, CancellationToken cancellationToken = default)
    {
        var entity = dto.ToEntity(userId, Zone);
        dbContext.CalendarEvents.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<CalendarEventDto?> UpdateAsync(Guid userId, Guid id, UpdateCalendarEventDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.CalendarEvents.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        dto.ApplyTo(entity, Zone);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<CancelOccurrenceResult> CancelOccurrenceAsync(Guid userId, Guid id, DateOnly date, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.CalendarEvents.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id, cancellationToken);
        if (entity is null)
        {
            return CancelOccurrenceResult.NotFound;
        }

        if (entity.Recurrence == CalendarRecurrence.None || !CalendarSchedule.HasOccurrenceOn(entity.ToDto(), date, Zone))
        {
            return CancelOccurrenceResult.NoOccurrence;
        }

        if (!entity.CancelledDates.Contains(date))
        {
            // En ny liste, så EF Core ser ændringen i JSON-kolonnen.
            entity.CancelledDates = [.. entity.CancelledDates, date];
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return CancelOccurrenceResult.Cancelled;
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.CalendarEvents.Where(x => x.UserId == userId && x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<List<CalendarOccurrenceDto>> GetRemindersDueAsync(DateTime now, CancellationToken cancellationToken = default)
    {
        // En påmindelse, når aftalen begynder (0 minutter før), kan først komme fra starten, så den har et minuts margen (ReminderGrace).
        var from = now - CalendarEventLimits.ReminderGrace;
        var until = now.AddMinutes(CalendarEventLimits.MaxReminderMinutes);
        var series = await dbContext.CalendarEvents.AsNoTracking()
            .Where(x => x.ReminderMinutes != null && x.RangeStart < until && (x.RangeEnd == null || x.RangeEnd > from))
            .Select(CalendarEventMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);
        return series.SelectMany(x => CalendarSchedule.Occurrences(x, from, until, Zone))
            .Where(x => x.StartsAt > from && x.StartsAt.AddMinutes(-x.ReminderMinutes!.Value) <= now)
            .OrderBy(x => x.StartsAt)
            .ToList();
    }

    public Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.CalendarEvents.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}
