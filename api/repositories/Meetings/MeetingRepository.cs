using api.Data;
using api.Data.Models;
using api.Repositories.Meetings.Dtos;
using api.Repositories.Meetings.Interfaces;
using api.Repositories.Meetings.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.Meetings;

/// <summary>Møderne. Deltagere, noter og markeringer bruges kun gennem mødet og ejes derfor her (repositories.md regel 4).</summary>
public class MeetingRepository(ApiDbContext dbContext) : IMeetingRepository
{
    public async Task<MeetingDto> CreateAsync(Guid userId, CreateMeetingDto dto, CancellationToken cancellationToken = default)
    {
        var entity = dto.ToEntity(userId);
        dbContext.Meetings.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(userId, entity.Id, cancellationToken))!;
    }

    // Deltagerne, noterne og markeringerne hentes hver for sig (step 24). I én forespørgsel ganges de sammen: et møde med 10 deltagere,
    // 200 noter og 300 markeringer tog 11-12 s mod 3-14 ms delt.
    public Task<MeetingDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Meetings.AsNoTracking()
            .Where(x => x.UserId == userId && x.Id == id)
            .AsSplitQuery()
            .Select(MeetingMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<MeetingListItemDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Meetings.AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.StartedAt ?? x.CreatedAt).ThenByDescending(x => x.Id)
            .Select(MeetingMapper.ToListItemDtoExpression)
            .ToListAsync(cancellationToken);

    public async Task<bool> SetProjectAsync(Guid userId, Guid id, Guid? projectId, CancellationToken cancellationToken = default) =>
        await dbContext.Meetings.Where(x => x.UserId == userId && x.Id == id)
            .ExecuteUpdateAsync(x => x.SetProperty(m => m.ProjectId, projectId), cancellationToken) > 0;

    public Task<List<MeetingListItemDto>> GetForProjectAsync(Guid userId, Guid projectId, CancellationToken cancellationToken = default) =>
        dbContext.Meetings.AsNoTracking()
            .Where(x => x.UserId == userId && x.ProjectId == projectId)
            .OrderByDescending(x => x.StartedAt ?? x.CreatedAt).ThenByDescending(x => x.Id)
            .Select(MeetingMapper.ToListItemDtoExpression)
            .ToListAsync(cancellationToken);

    public async Task<Dictionary<Guid, int>> CountByProjectAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.Meetings.AsNoTracking()
            .Where(x => x.UserId == userId && x.ProjectId != null)
            .GroupBy(x => x.ProjectId!.Value)
            .Select(x => new { ProjectId = x.Key, Count = x.Count() })
            .ToDictionaryAsync(x => x.ProjectId, x => x.Count, cancellationToken);

    public async Task<List<MeetingListItemDto>> SearchAsync(Guid userId, IReadOnlyList<string> words, int take, CancellationToken cancellationToken = default)
    {
        if (words.Count == 0 || take <= 0)
        {
            return [];
        }

        // Titler og deltagernes navne scores i hukommelsen (en brugers møder er få), så æ, ø og å sammenlignes uden forskel på store og små.
        var candidates = await dbContext.Meetings.AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(x => new { x.Id, x.Title, Names = x.Participants.Select(p => p.Name).ToList() })
            .ToListAsync(cancellationToken);
        var scores = candidates
            .Select(x => new { x.Id, Score = words.Count(w => Contains(x.Title, w) || x.Names.Any(n => Contains(n, w))) })
            .Where(x => x.Score > 0)
            .ToDictionary(x => x.Id, x => x.Score);
        if (scores.Count == 0)
        {
            return [];
        }

        var ids = scores.Keys.ToList();
        var items = await dbContext.Meetings.AsNoTracking()
            .Where(x => x.UserId == userId && ids.Contains(x.Id))
            .Select(MeetingMapper.ToListItemDtoExpression)
            .ToListAsync(cancellationToken);
        return items.OrderByDescending(x => scores[x.Id]).ThenByDescending(x => x.StartedAt ?? x.CreatedAt).Take(take).ToList();
    }

    public async Task<MeetingDto?> UpdateAsync(Guid userId, Guid id, UpdateMeetingDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Meetings.Include(x => x.Participants).FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        // De nye deltagere tilføjes eksplicit: de har allerede et id (EntityBase), så EF ville ellers tro, at de findes, og rette dem.
        entity.Title = dto.Title;
        entity.ProjectId = dto.ProjectId;
        dbContext.MeetingParticipants.RemoveRange(entity.Participants);
        var participants = MeetingMapper.ToParticipants(dto.Participants);
        foreach (var participant in participants)
        {
            participant.MeetingId = entity.Id;
        }

        dbContext.MeetingParticipants.AddRange(participants);
        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(userId, id, cancellationToken);
    }

    public async Task<bool> StartRecordingAsync(Guid userId, Guid id, string recordingPath, DateTime startedAt, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Meetings.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        entity.Status = MeetingStatus.Recording;
        entity.RecordingPath = recordingPath;
        entity.StartedAt ??= startedAt;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> SetRecordingStateAsync(Guid userId, Guid id, MeetingStatus status, long durationMs, CancellationToken cancellationToken = default) =>
        await dbContext.Meetings.Where(x => x.UserId == userId && x.Id == id && x.Status != MeetingStatus.Stopped)
            .ExecuteUpdateAsync(x => x.SetProperty(m => m.Status, status).SetProperty(m => m.DurationMs, durationMs), cancellationToken) > 0;

    public async Task<bool> UpdateDurationAsync(Guid userId, Guid id, long durationMs, CancellationToken cancellationToken = default) =>
        await dbContext.Meetings.Where(x => x.UserId == userId && x.Id == id && x.DurationMs < durationMs)
            .ExecuteUpdateAsync(x => x.SetProperty(m => m.DurationMs, durationMs), cancellationToken) > 0;

    public async Task<bool> CompleteRecordingAsync(Guid userId, Guid id, CompleteMeetingRecordingDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Meetings.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        entity.Status = MeetingStatus.Stopped;
        entity.EndedAt = dto.EndedAt;
        entity.DurationMs = dto.DurationMs;
        entity.AudioFileId = dto.AudioFileId ?? entity.AudioFileId;
        entity.TranscriptFileId = dto.TranscriptFileId ?? entity.TranscriptFileId;
        entity.FolderId = dto.FolderId ?? entity.FolderId;
        entity.RecordingPath = null;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task<List<InterruptedMeetingDto>> GetInterruptedAsync(CancellationToken cancellationToken = default) =>
        dbContext.Meetings.AsNoTracking()
            .Where(x => x.Status == MeetingStatus.Recording || x.Status == MeetingStatus.Paused)
            .Select(x => new InterruptedMeetingDto { Id = x.Id, UserId = x.UserId, RecordingPath = x.RecordingPath, DurationMs = x.DurationMs })
            .ToListAsync(cancellationToken);

    public async Task<MeetingNoteDto?> AddNoteAsync(Guid userId, Guid meetingId, string text, long? atMs, CancellationToken cancellationToken = default)
    {
        if (!await dbContext.Meetings.AnyAsync(x => x.UserId == userId && x.Id == meetingId, cancellationToken))
        {
            return null;
        }

        var note = new MeetingNote { MeetingId = meetingId, Text = text, AtMs = atMs };
        dbContext.MeetingNotes.Add(note);
        await dbContext.SaveChangesAsync(cancellationToken);
        return note.ToDto();
    }

    public async Task<bool> DeleteNoteAsync(Guid userId, Guid meetingId, Guid noteId, CancellationToken cancellationToken = default) =>
        await dbContext.MeetingNotes
            .Where(x => x.Id == noteId && x.MeetingId == meetingId && dbContext.Meetings.Any(m => m.Id == meetingId && m.UserId == userId))
            .ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<MeetingMarkerDto?> AddMarkerAsync(Guid userId, Guid meetingId, MeetingMarkerKind kind, long atMs, string? text,
        CancellationToken cancellationToken = default)
    {
        if (!await dbContext.Meetings.AnyAsync(x => x.UserId == userId && x.Id == meetingId, cancellationToken))
        {
            return null;
        }

        var marker = new MeetingMarker { MeetingId = meetingId, Kind = kind, AtMs = atMs, Text = text };
        dbContext.MeetingMarkers.Add(marker);
        await dbContext.SaveChangesAsync(cancellationToken);
        return marker.ToDto();
    }

    public async Task<bool> DeleteMarkerAsync(Guid userId, Guid meetingId, Guid markerId, CancellationToken cancellationToken = default) =>
        await dbContext.MeetingMarkers
            .Where(x => x.Id == markerId && x.MeetingId == meetingId && dbContext.Meetings.Any(m => m.Id == meetingId && m.UserId == userId))
            .ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Meetings.Where(x => x.UserId == userId && x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    public Task<List<string>> GetRecordingPathsAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Meetings.AsNoTracking()
            .Where(x => x.UserId == userId && x.RecordingPath != null)
            .Select(x => x.RecordingPath!)
            .ToListAsync(cancellationToken);

    public Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Meetings.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);

    public async Task<bool> SetRetranscriptionAsync(Guid userId, Guid id, RetranscriptionStatus status, string? error, DateTime? at,
        CancellationToken cancellationToken = default) =>
        await dbContext.Meetings.Where(x => x.UserId == userId && x.Id == id)
            .ExecuteUpdateAsync(x => x
                .SetProperty(m => m.RetranscriptionStatus, status)
                .SetProperty(m => m.RetranscriptionError, error)
                .SetProperty(m => m.RetranscribedAt, m => at ?? m.RetranscribedAt)
                .SetProperty(m => m.UpdatedAt, DateTime.UtcNow), cancellationToken) > 0;

    public Task<MeetingRefDto?> GetNextRetranscriptionAsync(CancellationToken cancellationToken = default) =>
        dbContext.Meetings.AsNoTracking()
            .Where(x => x.RetranscriptionStatus == RetranscriptionStatus.Queued && x.Status == MeetingStatus.Stopped)
            .OrderBy(x => x.UpdatedAt)
            .Select(x => new MeetingRefDto { MeetingId = x.Id, UserId = x.UserId })
            .FirstOrDefaultAsync(cancellationToken);

    public Task<int> ResetRunningRetranscriptionsAsync(CancellationToken cancellationToken = default) =>
        dbContext.Meetings.Where(x => x.RetranscriptionStatus == RetranscriptionStatus.Running)
            .ExecuteUpdateAsync(x => x.SetProperty(m => m.RetranscriptionStatus, RetranscriptionStatus.Queued), cancellationToken);

    public Task<List<MeetingRefDto>> GetPendingMemoryAsync(int take, CancellationToken cancellationToken = default) =>
        dbContext.Meetings.AsNoTracking()
            .Where(x => x.Status == MeetingStatus.Stopped && x.MemoryProcessedAt == null &&
                        dbContext.MeetingReports.Any(r => r.MeetingId == x.Id && r.Status == MeetingReportStatus.Ready))
            .OrderBy(x => x.EndedAt)
            .Take(take)
            .Select(x => new MeetingRefDto { MeetingId = x.Id, UserId = x.UserId })
            .ToListAsync(cancellationToken);

    public async Task<bool> SetMemoryProcessedAsync(Guid userId, Guid id, DateTime processedAt, CancellationToken cancellationToken = default) =>
        await dbContext.Meetings.Where(x => x.UserId == userId && x.Id == id)
            .ExecuteUpdateAsync(x => x.SetProperty(m => m.MemoryProcessedAt, processedAt), cancellationToken) > 0;

    private static bool Contains(string value, string word) => value.Contains(word, StringComparison.OrdinalIgnoreCase);
}
