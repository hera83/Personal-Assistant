using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.Meetings;
using api.Managers.Meetings.Dtos;
using api.Managers.Meetings.Interfaces;
using api.Repositories.AiServerModels.Interfaces;
using api.Repositories.DocumentChunks;
using api.Repositories.DocumentFiles.Dtos;
using api.Repositories.DocumentFiles.Interfaces;
using api.Repositories.DocumentFolders;
using api.Repositories.DocumentFolders.Interfaces;
using api.Repositories.Meetings.Dtos;
using api.Repositories.Meetings.Interfaces;
using api.Repositories.Projects.Interfaces;
using api.Repositories.ModelRoles.Interfaces;
using api.Repositories.TranscriptSegments.Interfaces;
using api.Repositories.UserSettings.Interfaces;

namespace api.Managers.Meetings;

/// <summary>
/// Møderne (step 15). Optagelsen og transskriptionen ligger i MeetingManager.Recording.cs. Mødets mappe hedder "Møder/&lt;dato&gt; &lt;titel&gt;"
/// i dokumenterne (step 14), og lyden og Transskription.md lægges i den, når optagelsen stopper. Lyden gemmes, indtil brugeren sletter
/// den, og kan slettes for sig (til papirkurven) uden at slette mødet.
/// </summary>
public partial class MeetingManager(
    IMeetingRepository meetings,
    ITranscriptSegmentRepository segments,
    IDocumentFolderRepository folders,
    IDocumentFileRepository files,
    IModelRoleRepository modelRoles,
    IAiServerModelRepository aiServerModels,
    IUserSettingRepository userSettings,
    IProjectRepository projects,
    AiAdapterFactory adapters,
    MeetingRecordings recordings,
    IConfiguration configuration,
    TimeProvider time,
    ILogger<MeetingManager> logger) : IMeetingManager
{
    public const int MaxParticipants = 50;
    public const int MaxNoteLength = 2000;
    public const int MaxMarkerTextLength = 500;

    private DateTime Now => time.GetUtcNow().UtcDateTime;

    public async Task<SaveMeetingResultDto> CreateAsync(Guid userId, NewMeetingDto dto, CancellationToken cancellationToken = default)
    {
        if (!dto.ConsentConfirmed)
        {
            return new SaveMeetingResultDto
            {
                Outcome = MeetingOutcome.ConsentMissing,
                Field = nameof(NewMeetingDto.ConsentConfirmed),
                Error = "Bekræft, at deltagerne er informeret om optagelsen, og at den gemmes, indtil den slettes."
            };
        }

        var invalid = Validate(dto) ?? await ProjectErrorAsync(userId, dto.ProjectId, cancellationToken);
        if (invalid is not null)
        {
            return invalid;
        }

        var title = Clean(dto.Title);
        var folderId = await CreateFolderAsync(userId, title, cancellationToken);
        var meeting = await meetings.CreateAsync(userId, new CreateMeetingDto
        {
            Title = title,
            FolderId = folderId,
            ConsentConfirmedAt = Now,
            Participants = Participants(dto),
            ProjectId = dto.ProjectId
        }, cancellationToken);
        return new SaveMeetingResultDto { Outcome = MeetingOutcome.Success, Meeting = meeting };
    }

    public async Task<SaveMeetingResultDto> UpdateAsync(Guid userId, Guid id, NewMeetingDto dto, CancellationToken cancellationToken = default)
    {
        var invalid = Validate(dto) ?? await ProjectErrorAsync(userId, dto.ProjectId, cancellationToken);
        if (invalid is not null)
        {
            return invalid;
        }

        var meeting = await meetings.UpdateAsync(userId, id,
            new UpdateMeetingDto { Title = Clean(dto.Title), Participants = Participants(dto), ProjectId = dto.ProjectId }, cancellationToken);
        return new SaveMeetingResultDto { Outcome = meeting is null ? MeetingOutcome.NotFound : MeetingOutcome.Success, Meeting = meeting };
    }

    public async Task<MeetingDetailsDto?> GetAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var meeting = await meetings.GetByIdAsync(userId, id, cancellationToken);
        if (meeting is null)
        {
            return null;
        }

        var live = Live(userId, id);
        var paths = meeting.FolderId is { } folderId ? await folders.GetPathsAsync(userId, [folderId], cancellationToken) : [];
        return new MeetingDetailsDto
        {
            Meeting = meeting,
            Segments = await segments.GetForMeetingAsync(userId, id, cancellationToken),
            Audio = await AudioAsync(userId, meeting.AudioFileId, cancellationToken),
            FolderPath = meeting.FolderId is { } folder && paths.TryGetValue(folder, out var path) ? path : null,
            Live = live is not null,
            DurationMs = live?.DurationMs ?? meeting.DurationMs
        };
    }

    public async Task<List<MeetingSummaryDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var all = await meetings.GetAllAsync(userId, cancellationToken);
        var audioIds = all.Where(x => x.AudioFileId is not null).Select(x => x.AudioFileId!.Value).ToList();
        var audio = await AudioFilesAsync(userId, audioIds, cancellationToken);
        return all.Select(x => new MeetingSummaryDto
        {
            Id = x.Id,
            Title = x.Title,
            Status = x.Status,
            StartedAt = x.StartedAt,
            EndedAt = x.EndedAt,
            DurationMs = Live(userId, x.Id)?.DurationMs ?? x.DurationMs,
            ParticipantCount = x.ParticipantCount,
            Audio = x.AudioFileId is { } fileId ? audio.GetValueOrDefault(fileId) : null,
            CreatedAt = x.CreatedAt,
            ReportStatus = x.ReportStatus,
            ReportReviewed = x.ReportReviewed,
            ProjectId = x.ProjectId
        }).ToList();
    }

    public async Task<MeetingAudioOverviewDto> GetAudioOverviewAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        // Lyd i papirkurven er allerede ryddet op og ses under Dokumenter → Papirkurv.
        var items = (await GetAllAsync(userId, cancellationToken)).Where(x => x.Audio is { InTrash: false }).ToList();
        return new MeetingAudioOverviewDto { Items = items, TotalBytes = items.Sum(x => x.Audio!.SizeBytes) };
    }

    public async Task<MeetingNoteDto?> AddNoteAsync(Guid userId, Guid id, string text, long? atMs, CancellationToken cancellationToken = default)
    {
        text = text.Trim();
        if (text.Length == 0 || text.Length > MaxNoteLength)
        {
            return null;
        }

        return await meetings.AddNoteAsync(userId, id, text, atMs ?? Live(userId, id)?.DurationMs, cancellationToken);
    }

    public Task<bool> DeleteNoteAsync(Guid userId, Guid id, Guid noteId, CancellationToken cancellationToken = default) =>
        meetings.DeleteNoteAsync(userId, id, noteId, cancellationToken);

    public async Task<MeetingMarkerDto?> AddMarkerAsync(Guid userId, Guid id, MeetingMarkerKind kind, long? atMs, string? text,
        CancellationToken cancellationToken = default)
    {
        text = string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        if (text?.Length > MaxMarkerTextLength)
        {
            return null;
        }

        return await meetings.AddMarkerAsync(userId, id, kind, atMs ?? Live(userId, id)?.DurationMs ?? 0, text, cancellationToken);
    }

    public Task<bool> DeleteMarkerAsync(Guid userId, Guid id, Guid markerId, CancellationToken cancellationToken = default) =>
        meetings.DeleteMarkerAsync(userId, id, markerId, cancellationToken);

    public async Task<MeetingOutcome> DeleteAudioAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var meeting = await meetings.GetByIdAsync(userId, id, cancellationToken);
        if (meeting is null)
        {
            return MeetingOutcome.NotFound;
        }

        using var claim = recordings.TryClaim(id);
        if (claim is null || Live(userId, id) is not null)
        {
            return MeetingOutcome.Recording;
        }

        return meeting.AudioFileId is { } fileId && await files.TrashAsync(userId, fileId, Now, cancellationToken)
            ? MeetingOutcome.Success
            : MeetingOutcome.NoAudio;
    }

    public async Task<MeetingOutcome> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var meeting = await meetings.GetByIdAsync(userId, id, cancellationToken);
        if (meeting is null)
        {
            return MeetingOutcome.NotFound;
        }

        // Mens optagelsen kører eller bliver afsluttet, kan mødet ikke slettes.
        using var claim = recordings.TryClaim(id);
        if (claim is null || Live(userId, id) is not null)
        {
            return MeetingOutcome.Recording;
        }

        // Mappen med lyd og transskription i papirkurven (som fra siden Dokumenter), så den kan gendannes, og så mødet.
        if (meeting.FolderId is { } folderId)
        {
            var now = Now;
            var trashed = await folders.TrashAsync(userId, folderId, now, cancellationToken);
            if (trashed.Count > 0)
            {
                await files.TrashInFoldersAsync(userId, trashed, folderId, now, cancellationToken);
            }
        }

        // Lyd, der aldrig fik sin række (api genstartede under optagelsen, og mødet slettes før oprydningen), slettes også. Har lyden sin
        // række, ligger den i papirkurven med mappen og kan gendannes.
        if (meeting.RecordingPath is { } recordingPath)
        {
            await files.DeleteRecordingAsync(recordingPath, cancellationToken);
        }

        return await meetings.DeleteAsync(userId, id, cancellationToken) ? MeetingOutcome.Success : MeetingOutcome.NotFound;
    }

    public async Task<DocumentFileContentDto?> GetAudioAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var meeting = await meetings.GetByIdAsync(userId, id, cancellationToken);
        return meeting?.AudioFileId is { } fileId ? await files.GetContentAsync(userId, fileId, cancellationToken) : null;
    }

    public async Task<List<MeetingFoundDto>> FindAsync(Guid userId, string query, int take, CancellationToken cancellationToken = default)
    {
        var words = DocumentSearchQuery.SearchWords(query);
        if (words.Count == 0)
        {
            return [];
        }

        var byTitle = await meetings.SearchAsync(userId, words, take * 2, cancellationToken);
        var byTranscript = await segments.SearchAsync(userId, words, take * 2, cancellationToken);
        var all = byTranscript.Count == 0 ? [] : (await meetings.GetAllAsync(userId, cancellationToken)).ToDictionary(x => x.Id);
        var found = new Dictionary<Guid, (MeetingFoundDto Item, int Score)>();
        foreach (var meeting in byTitle)
        {
            found[meeting.Id] = (ToFound(meeting), 100);
        }

        foreach (var hit in byTranscript)
        {
            var item = found.TryGetValue(hit.MeetingId, out var existing) ? existing.Item : all.TryGetValue(hit.MeetingId, out var meeting) ? ToFound(meeting) : null;
            if (item is null)
            {
                continue;
            }

            item.Excerpt = hit.Text.Length <= 300 ? hit.Text : hit.Text[..300] + " …";
            item.ExcerptAtMs = hit.StartMs;
            found[hit.MeetingId] = (item, existing.Score + hit.Score);
        }

        return found.Values.OrderByDescending(x => x.Score).ThenByDescending(x => x.Item.StartedAt).Take(take).Select(x => x.Item).ToList();
    }

    public async Task<MeetingTranscriptDto?> GetTranscriptAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var meeting = await meetings.GetByIdAsync(userId, id, cancellationToken);
        if (meeting is null)
        {
            return null;
        }

        var settings = await userSettings.GetAsync(userId, cancellationToken);
        return new MeetingTranscriptDto
        {
            Id = meeting.Id,
            Title = meeting.Title,
            StartedAt = meeting.StartedAt,
            DurationMs = Live(userId, id)?.DurationMs ?? meeting.DurationMs,
            Live = Live(userId, id) is not null,
            AssistantName = settings.AssistantName,
            Participants = meeting.Participants.Select(x => x.Name).ToList(),
            Segments = await segments.GetForMeetingAsync(userId, id, cancellationToken)
        };
    }

    /// <summary>Optagelsen, der kører for mødet, når den tilhører brugeren.</summary>
    private MeetingRecording? Live(Guid userId, Guid id) => recordings.Find(id) is { } recording && recording.UserId == userId ? recording : null;

    private static MeetingFoundDto ToFound(MeetingListItemDto meeting) => new()
    {
        Id = meeting.Id,
        Title = meeting.Title,
        StartedAt = meeting.StartedAt,
        DurationMs = meeting.DurationMs
    };

    /// <summary>Mappen "Møder/&lt;dato&gt; &lt;titel&gt;" med et nummer, hvis navnet er taget. null, hvis den ikke kan oprettes.</summary>
    private async Task<Guid?> CreateFolderAsync(Guid userId, string title, CancellationToken cancellationToken)
    {
        var root = (await folders.EnsureRootsAsync(userId, cancellationToken)).FirstOrDefault(x => x.Root == DocumentRoot.Meetings && x.IsRoot);
        if (root is null)
        {
            return null;
        }

        var local = TimeZoneInfo.ConvertTimeFromUtc(Now, time.LocalTimeZone);
        var taken = (await folders.GetChildrenAsync(userId, root.Id, cancellationToken)).Select(x => x.Name);
        var name = DocumentPath.UniqueName(MeetingTexts.FolderName(local, title), taken, isFile: false);
        return (await folders.CreateAsync(userId, root.Id, name, cancellationToken))?.Id;
    }

    private async Task<MeetingAudioDto?> AudioAsync(Guid userId, Guid? fileId, CancellationToken cancellationToken)
    {
        if (fileId is null)
        {
            return null;
        }

        var file = (await files.GetByIdsAsync(userId, [fileId.Value], cancellationToken)).FirstOrDefault() ?? await files.GetInTrashAsync(userId, fileId.Value, cancellationToken);
        return file is null ? null : new MeetingAudioDto { FileId = file.Id, Name = file.Name, SizeBytes = file.SizeBytes, InTrash = file.DeletedAt is not null };
    }

    private async Task<Dictionary<Guid, MeetingAudioDto>> AudioFilesAsync(Guid userId, List<Guid> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        var result = (await files.GetByIdsAsync(userId, ids, cancellationToken))
            .ToDictionary(x => x.Id, x => new MeetingAudioDto { FileId = x.Id, Name = x.Name, SizeBytes = x.SizeBytes });
        foreach (var file in (await files.GetTrashAsync(userId, cancellationToken)).Where(x => ids.Contains(x.Id)))
        {
            result[file.Id] = new MeetingAudioDto { FileId = file.Id, Name = file.Name, SizeBytes = file.SizeBytes, InTrash = true };
        }

        return result;
    }

    /// <summary>Et projekt, der ikke er brugerens, er en fejl på feltet (step 18).</summary>
    private async Task<SaveMeetingResultDto?> ProjectErrorAsync(Guid userId, Guid? projectId, CancellationToken cancellationToken) =>
        projectId is { } id && await projects.GetByIdAsync(userId, id, cancellationToken) is null
            ? new SaveMeetingResultDto { Outcome = MeetingOutcome.Invalid, Field = nameof(NewMeetingDto.ProjectId), Error = "Projektet findes ikke." }
            : null;

    private static SaveMeetingResultDto? Validate(NewMeetingDto dto)
    {
        var title = Clean(dto.Title);
        if (title.Length == 0)
        {
            return Invalid(nameof(NewMeetingDto.Title), "Skriv mødets titel.");
        }

        if (title.Length > MeetingTexts.MaxTitleLength)
        {
            return Invalid(nameof(NewMeetingDto.Title), $"Titlen må højst være {MeetingTexts.MaxTitleLength} tegn.");
        }

        if (dto.Participants.Count > MaxParticipants)
        {
            return Invalid(nameof(NewMeetingDto.Participants), $"Højst {MaxParticipants} deltagere.");
        }

        if (dto.Participants.Any(x => Clean(x.Name).Length is 0 or > 200 || x.Email?.Trim().Length > 320))
        {
            return Invalid(nameof(NewMeetingDto.Participants), "Hver deltager skal have et navn på højst 200 tegn og en e-mail på højst 320 tegn.");
        }

        return null;
    }

    private static SaveMeetingResultDto Invalid(string field, string error) =>
        new() { Outcome = MeetingOutcome.Invalid, Field = field, Error = error };

    private static List<MeetingParticipantDto> Participants(NewMeetingDto dto) =>
        dto.Participants.Select(x => new MeetingParticipantDto
        {
            Name = Clean(x.Name),
            Email = string.IsNullOrWhiteSpace(x.Email) ? null : x.Email.Trim()
        }).ToList();

    private static string Clean(string? text) => string.Join(' ', (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
