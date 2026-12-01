using api.Data.Models;
using api.Repositories.Meetings.Dtos;

namespace api.Repositories.Meetings.Interfaces;

/// <summary>Møderne (step 15) med deltagere, noter og markeringer. Bruger-ejet: alle metoder filtrerer på brugeren, undtagen GetInterruptedAsync.</summary>
public interface IMeetingRepository
{
    Task<MeetingDto> CreateAsync(Guid userId, CreateMeetingDto dto, CancellationToken cancellationToken = default);

    Task<MeetingDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Brugerens møder, nyeste først (startet eller oprettet).</summary>
    Task<List<MeetingListItemDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Knytter mødet til et projekt eller fjerner tilknytningen (null) (step 18). Kalderen har tjekket projektet. false: intet møde.</summary>
    Task<bool> SetProjectAsync(Guid userId, Guid id, Guid? projectId, CancellationToken cancellationToken = default);

    /// <summary>Projektets møder, nyeste først (step 18).</summary>
    Task<List<MeetingListItemDto>> GetForProjectAsync(Guid userId, Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>Antallet af møder pr. projekt (step 18).</summary>
    Task<Dictionary<Guid, int>> CountByProjectAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Møder, hvor titlen eller en deltagers navn indeholder et af ordene, nyeste først.</summary>
    Task<List<MeetingListItemDto>> SearchAsync(Guid userId, IReadOnlyList<string> words, int take, CancellationToken cancellationToken = default);

    /// <summary>Titel og deltagere. null, hvis mødet ikke findes.</summary>
    Task<MeetingDto?> UpdateAsync(Guid userId, Guid id, UpdateMeetingDto dto, CancellationToken cancellationToken = default);

    /// <summary>Optagelsen starter: status Recording, lydfilens sti og starttidspunktet (første gang). false, hvis mødet ikke findes.</summary>
    Task<bool> StartRecordingAsync(Guid userId, Guid id, string recordingPath, DateTime startedAt, CancellationToken cancellationToken = default);

    /// <summary>Pause eller videre (Recording eller Paused) og længden indtil nu.</summary>
    Task<bool> SetRecordingStateAsync(Guid userId, Guid id, MeetingStatus status, long durationMs, CancellationToken cancellationToken = default);

    /// <summary>Længden indtil nu, mens der optages, så den er kendt, hvis api genstartes midt i optagelsen.</summary>
    Task<bool> UpdateDurationAsync(Guid userId, Guid id, long durationMs, CancellationToken cancellationToken = default);

    /// <summary>Optagelsen er stoppet: status Stopped, længden og filerne. Stien til lydfilen ryddes.</summary>
    Task<bool> CompleteRecordingAsync(Guid userId, Guid id, CompleteMeetingRecordingDto dto, CancellationToken cancellationToken = default);

    /// <summary>Alle møder, der optager eller holder pause (på tværs af brugere), til oprydning efter en genstart.</summary>
    Task<List<InterruptedMeetingDto>> GetInterruptedAsync(CancellationToken cancellationToken = default);

    Task<MeetingNoteDto?> AddNoteAsync(Guid userId, Guid meetingId, string text, long? atMs, CancellationToken cancellationToken = default);

    Task<bool> DeleteNoteAsync(Guid userId, Guid meetingId, Guid noteId, CancellationToken cancellationToken = default);

    Task<MeetingMarkerDto?> AddMarkerAsync(Guid userId, Guid meetingId, MeetingMarkerKind kind, long atMs, string? text, CancellationToken cancellationToken = default);

    Task<bool> DeleteMarkerAsync(Guid userId, Guid meetingId, Guid markerId, CancellationToken cancellationToken = default);

    /// <summary>Sletter mødet med deltagere, noter, markeringer og transskription (cascade). Mappen og filerne slettes af kalderen.</summary>
    Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Lydfilerne, brugerens møder har optaget til (også dem, der aldrig fik deres række), til sletning af brugerens data.</summary>
    Task<List<string>> GetRecordingPathsAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Sletter brugerens møder med deltagere, noter, markeringer og transskription (cascade).</summary>
    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Transskribér igen (step 16): status, fejlen (null rydder den) og tidspunktet, når den er færdig. false, når mødet ikke findes.</summary>
    Task<bool> SetRetranscriptionAsync(Guid userId, Guid id, RetranscriptionStatus status, string? error, DateTime? at,
        CancellationToken cancellationToken = default);

    /// <summary>Det møde, der har stået længst i kø til Transskribér igen, på tværs af brugere (baggrundsjobbet).</summary>
    Task<MeetingRefDto?> GetNextRetranscriptionAsync(CancellationToken cancellationToken = default);

    /// <summary>Ved opstart: Transskribér igen, der var i gang, da api stoppede, kommer i kø igen. Returnerer antallet.</summary>
    Task<int> ResetRunningRetranscriptionsAsync(CancellationToken cancellationToken = default);

    /// <summary>Stoppede møder med et færdigt referat, som hukommelsens baggrundsjob ikke har set endnu (på tværs af brugere), ældste først.</summary>
    Task<List<MeetingRefDto>> GetPendingMemoryAsync(int take, CancellationToken cancellationToken = default);

    /// <summary>Hukommelsens baggrundsjob har set mødet.</summary>
    Task<bool> SetMemoryProcessedAsync(Guid userId, Guid id, DateTime processedAt, CancellationToken cancellationToken = default);
}
