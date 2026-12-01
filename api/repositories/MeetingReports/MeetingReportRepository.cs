using api.Data;
using api.Data.Models;
using api.Repositories.MeetingReports.Dtos;
using api.Repositories.MeetingReports.Interfaces;
using api.Repositories.MeetingReports.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.MeetingReports;

/// <summary>
/// Mødereferaterne (step 16). Punkterne (hovedpunkter, beslutninger og åbne spørgsmål) bruges kun gennem referatet og ejes derfor her
/// (repositories.md regel 4). Opgaverne har deres egen tabel og eget repository (TaskItems).
/// </summary>
public class MeetingReportRepository(ApiDbContext dbContext) : IMeetingReportRepository
{
    public Task<MeetingReportDto?> GetByMeetingAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default) =>
        dbContext.MeetingReports.AsNoTracking()
            .Where(x => x.UserId == userId && x.MeetingId == meetingId)
            .Select(MeetingReportMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<MeetingReportDto?> EnsureAsync(Guid userId, Guid meetingId, MeetingReportStatus status, CancellationToken cancellationToken = default)
    {
        if (await GetByMeetingAsync(userId, meetingId, cancellationToken) is { } existing)
        {
            return existing;
        }

        if (!await dbContext.Meetings.AnyAsync(x => x.UserId == userId && x.Id == meetingId, cancellationToken))
        {
            return null;
        }

        dbContext.MeetingReports.Add(new MeetingReport { UserId = userId, MeetingId = meetingId, Status = status });
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Et andet kald oprettede referatet i samme øjeblik (det unikke indeks på MeetingId), eller mødet blev slettet imens.
            dbContext.ChangeTracker.Clear();
        }

        return await GetByMeetingAsync(userId, meetingId, cancellationToken);
    }

    public Task<List<MeetingWithoutReportDto>> GetStoppedMeetingsWithoutReportAsync(int take, CancellationToken cancellationToken = default) =>
        dbContext.Meetings.AsNoTracking()
            // Et referat med forslag fra mødet (Live) får sin rigtige status, når mødet er stoppet (step 17).
            .Where(x => x.Status == MeetingStatus.Stopped && !dbContext.MeetingReports.Any(r => r.MeetingId == x.Id && r.Status != MeetingReportStatus.Live))
            .OrderBy(x => x.EndedAt)
            .Take(take)
            .Select(x => new MeetingWithoutReportDto { MeetingId = x.Id, UserId = x.UserId })
            .ToListAsync(cancellationToken);

    public Task<List<LiveMeetingDto>> GetLiveMeetingsAsync(CancellationToken cancellationToken = default) =>
        dbContext.Meetings.AsNoTracking()
            .Where(x => x.Status == MeetingStatus.Recording)
            .Select(x => new LiveMeetingDto
            {
                MeetingId = x.Id,
                UserId = x.UserId,
                StartedAt = x.StartedAt,
                LiveExtractedMs = x.Report != null ? x.Report.LiveExtractedMs : 0,
                LiveExtractedAt = x.Report != null ? x.Report.LiveExtractedAt : null
            })
            .ToListAsync(cancellationToken);

    public Task<List<MeetingReportItemDto>> GetLiveItemsAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default) =>
        dbContext.MeetingReportItems.AsNoTracking()
            .Where(x => x.LiveStatus != null &&
                        dbContext.MeetingReports.Any(r => r.Id == x.MeetingReportId && r.UserId == userId && r.MeetingId == meetingId))
            .OrderBy(x => x.Ordinal)
            .Select(MeetingReportMapper.ToItemDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<LiveItemDto?> GetLiveItemAsync(Guid userId, Guid itemId, CancellationToken cancellationToken = default) =>
        (from item in dbContext.MeetingReportItems.AsNoTracking()
         join report in dbContext.MeetingReports.AsNoTracking() on item.MeetingReportId equals report.Id
         where item.Id == itemId && item.LiveStatus != null && report.UserId == userId
         select new LiveItemDto
         {
             Item = new MeetingReportItemDto
             {
                 Id = item.Id,
                 Kind = item.Kind,
                 Text = item.Text,
                 Origin = item.Origin,
                 SourceMs = item.SourceMs,
                 Ordinal = item.Ordinal,
                 LiveStatus = item.LiveStatus
             },
             MeetingId = report.MeetingId,
             ReportStatus = report.Status
         }).FirstOrDefaultAsync(cancellationToken);

    public async Task<List<MeetingReportItemDto>> AddLiveItemsAsync(Guid userId, Guid meetingId, IReadOnlyList<SaveMeetingReportItemDto> items,
        CancellationToken cancellationToken = default)
    {
        var reportId = await dbContext.MeetingReports.Where(x => x.UserId == userId && x.MeetingId == meetingId).Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (reportId is not { } id || items.Count == 0)
        {
            return [];
        }

        var last = await dbContext.MeetingReportItems.Where(x => x.MeetingReportId == id).MaxAsync(x => (int?)x.Ordinal, cancellationToken) ?? -1;
        var entities = items.Select((item, index) => item.ToEntity(id, last + 1 + index)).ToList();
        dbContext.MeetingReportItems.AddRange(entities);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entities.Select(x => x.ToItemDto()).ToList();
    }

    public async Task<MeetingReportItemDto?> UpdateLiveItemAsync(Guid userId, Guid itemId, LiveSuggestionStatus status, string? text,
        CancellationToken cancellationToken = default)
    {
        var item = await dbContext.MeetingReportItems.FirstOrDefaultAsync(x => x.Id == itemId && x.LiveStatus != null &&
                                                                              dbContext.MeetingReports.Any(r => r.Id == x.MeetingReportId && r.UserId == userId),
            cancellationToken);
        if (item is null)
        {
            return null;
        }

        item.LiveStatus = status;
        if (status == LiveSuggestionStatus.Confirmed)
        {
            // Et bekræftet forslag er besluttet (step 17).
            item.Origin = MeetingItemOrigin.Decided;
        }

        if (text is not null)
        {
            item.Text = text;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return item.ToItemDto();
    }

    public async Task<bool> SetLiveExtractedAsync(Guid userId, Guid meetingId, long extractedMs, DateTime extractedAt,
        CancellationToken cancellationToken = default) =>
        await dbContext.MeetingReports.Where(x => x.UserId == userId && x.MeetingId == meetingId)
            .ExecuteUpdateAsync(x => x.SetProperty(r => r.LiveExtractedMs, extractedMs).SetProperty(r => r.LiveExtractedAt, extractedAt), cancellationToken) > 0;

    public Task<PendingMeetingReportDto?> GetNextPendingAsync(CancellationToken cancellationToken = default) =>
        dbContext.MeetingReports.AsNoTracking()
            .Where(x => x.Status == MeetingReportStatus.Pending &&
                        dbContext.Meetings.Any(m => m.Id == x.MeetingId &&
                                                    m.RetranscriptionStatus != RetranscriptionStatus.Queued &&
                                                    m.RetranscriptionStatus != RetranscriptionStatus.Running))
            .OrderBy(x => x.UpdatedAt)
            .Select(x => new PendingMeetingReportDto { Id = x.Id, UserId = x.UserId, MeetingId = x.MeetingId })
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> SetStatusAsync(Guid userId, Guid meetingId, MeetingReportStatus status, string? error,
        CancellationToken cancellationToken = default) =>
        await dbContext.MeetingReports.Where(x => x.UserId == userId && x.MeetingId == meetingId)
            .ExecuteUpdateAsync(x => x
                .SetProperty(r => r.Status, status)
                .SetProperty(r => r.Error, error)
                .SetProperty(r => r.UpdatedAt, DateTime.UtcNow), cancellationToken) > 0;

    public async Task<MeetingReportDto?> SaveGeneratedAsync(Guid userId, Guid meetingId, GeneratedMeetingReportDto dto,
        CancellationToken cancellationToken = default)
    {
        var entity = await LoadAsync(userId, meetingId, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        entity.Status = MeetingReportStatus.Ready;
        entity.Summary = dto.Summary;
        entity.AssistantName = dto.AssistantName;
        entity.Model = dto.Model;
        entity.GeneratedAt = dto.GeneratedAt;
        entity.ReviewedAt = null;
        entity.Error = null;
        // Forslag under mødet, som brugeren har bekræftet eller afvist, bliver (step 17): de bekræftede står først, og de afviste er skjult.
        var kept = entity.Items.Where(x => x.LiveStatus is LiveSuggestionStatus.Confirmed or LiveSuggestionStatus.Rejected).ToList();
        dbContext.MeetingReportItems.RemoveRange(entity.Items.Except(kept));
        var confirmed = kept.Where(x => x.LiveStatus == LiveSuggestionStatus.Confirmed).GroupBy(x => x.Kind).ToDictionary(x => x.Key, x => x.OrderBy(i => i.Ordinal).ToList());
        foreach (var group in confirmed.Values)
        {
            for (var i = 0; i < group.Count; i++)
            {
                group[i].Ordinal = i;
            }
        }

        dbContext.MeetingReportItems.AddRange(Numbered(entity.Id, dto.Items, kind => confirmed.GetValueOrDefault(kind)?.Count ?? 0));
        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetByMeetingAsync(userId, meetingId, cancellationToken);
    }

    public async Task<MeetingReportDto?> UpdateSummaryAsync(Guid userId, Guid meetingId, string summary, IReadOnlyList<string> keyPoints,
        CancellationToken cancellationToken = default)
    {
        var entity = await LoadAsync(userId, meetingId, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        entity.Summary = summary;
        if (entity.Status is MeetingReportStatus.Empty or MeetingReportStatus.Failed)
        {
            // Brugeren skriver selv referatet.
            entity.Status = MeetingReportStatus.Ready;
            entity.Error = null;
        }

        dbContext.MeetingReportItems.RemoveRange(entity.Items.Where(x => x.Kind == MeetingReportItemKind.KeyPoint));
        dbContext.MeetingReportItems.AddRange(Numbered(entity.Id,
            keyPoints.Select(x => new SaveMeetingReportItemDto { Kind = MeetingReportItemKind.KeyPoint, Text = x, Origin = MeetingItemOrigin.Decided })));
        entity.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetByMeetingAsync(userId, meetingId, cancellationToken);
    }

    public async Task<MeetingReportDto?> ReplaceItemsAsync(Guid userId, Guid meetingId, MeetingReportItemKind kind, IReadOnlyList<SaveMeetingReportItemDto> items,
        CancellationToken cancellationToken = default)
    {
        var entity = await LoadAsync(userId, meetingId, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        // Afviste forslag fra mødet bliver (skjult), så referatet ikke tager dem med igen, når det laves igen (step 17).
        dbContext.MeetingReportItems.RemoveRange(entity.Items.Where(x => x.Kind == kind && x.LiveStatus != LiveSuggestionStatus.Rejected));
        dbContext.MeetingReportItems.AddRange(Numbered(entity.Id, items.Select(x => new SaveMeetingReportItemDto
        {
            Kind = kind,
            Text = x.Text,
            Origin = x.Origin,
            SourceMs = x.SourceMs,
            LiveStatus = x.LiveStatus == LiveSuggestionStatus.Confirmed ? LiveSuggestionStatus.Confirmed : null
        })));

        // Referatet er ændret, også når kun punkterne er, så Referat.md og listen kan se det.
        entity.UpdatedAt = DateTime.UtcNow;
        dbContext.Entry(entity).State = EntityState.Modified;
        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetByMeetingAsync(userId, meetingId, cancellationToken);
    }

    public async Task<MeetingReportDto?> SetReviewedAsync(Guid userId, Guid meetingId, DateTime? reviewedAt, CancellationToken cancellationToken = default)
    {
        var updated = await dbContext.MeetingReports.Where(x => x.UserId == userId && x.MeetingId == meetingId)
            .ExecuteUpdateAsync(x => x.SetProperty(r => r.ReviewedAt, reviewedAt).SetProperty(r => r.UpdatedAt, DateTime.UtcNow), cancellationToken);
        return updated == 0 ? null : await GetByMeetingAsync(userId, meetingId, cancellationToken);
    }

    public async Task<bool> SetReportFileAsync(Guid userId, Guid meetingId, Guid? fileId, DateTime writtenAt, CancellationToken cancellationToken = default) =>
        await dbContext.MeetingReports.Where(x => x.UserId == userId && x.MeetingId == meetingId)
            .ExecuteUpdateAsync(x => x.SetProperty(r => r.ReportFileId, fileId).SetProperty(r => r.ReportFileWrittenAt, writtenAt), cancellationToken) > 0;

    public Task<List<OutdatedReportFileDto>> GetOutdatedFilesAsync(DateTime changedBefore, int take, CancellationToken cancellationToken = default) =>
        dbContext.MeetingReports.AsNoTracking()
            .Where(x => x.Status == MeetingReportStatus.Ready && x.UpdatedAt < changedBefore &&
                        (x.ReportFileWrittenAt == null || x.ReportFileWrittenAt < x.UpdatedAt))
            .OrderBy(x => x.UpdatedAt)
            .Take(take)
            .Select(x => new OutdatedReportFileDto { UserId = x.UserId, MeetingId = x.MeetingId, UpdatedAt = x.UpdatedAt })
            .ToListAsync(cancellationToken);

    public async Task<bool> TouchAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default) =>
        await dbContext.MeetingReports.Where(x => x.UserId == userId && x.MeetingId == meetingId)
            .ExecuteUpdateAsync(x => x.SetProperty(r => r.UpdatedAt, DateTime.UtcNow), cancellationToken) > 0;

    public Task<int> ResetGeneratingAsync(CancellationToken cancellationToken = default) =>
        dbContext.MeetingReports.Where(x => x.Status == MeetingReportStatus.Generating)
            .ExecuteUpdateAsync(x => x.SetProperty(r => r.Status, MeetingReportStatus.Pending), cancellationToken);

    public Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.MeetingReports.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);

    private Task<MeetingReport?> LoadAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken) =>
        dbContext.MeetingReports.Include(x => x.Items).FirstOrDefaultAsync(x => x.UserId == userId && x.MeetingId == meetingId, cancellationToken);

    /// <summary>Punkterne med rækkefølgen inden for hver type, som de står i listen, evt. efter de punkter, der står før (start).</summary>
    private static IEnumerable<MeetingReportItem> Numbered(Guid reportId, IEnumerable<SaveMeetingReportItemDto> items, Func<MeetingReportItemKind, int>? start = null) =>
        items.GroupBy(x => x.Kind).SelectMany(group => group.Select((item, index) => item.ToEntity(reportId, (start?.Invoke(group.Key) ?? 0) + index)));
}
