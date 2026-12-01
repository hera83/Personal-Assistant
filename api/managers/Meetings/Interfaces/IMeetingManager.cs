using api.Data.Models;
using api.Infrastructure.Meetings;
using api.Managers.Meetings.Dtos;
using api.Repositories.DocumentFiles.Dtos;
using api.Repositories.Meetings.Dtos;

namespace api.Managers.Meetings.Interfaces;

/// <summary>
/// Møderne (step 15): oprettelse med samtykke, optagelse og transskription med rollen Tale ind, aktiveringsnavnet, mødets mappe og filer
/// i dokumenterne, noter og markeringer, sletning og værktøjernes søgning. Svar i møder laves af samtale-manageren (managers.md regel 6).
/// </summary>
public interface IMeetingManager
{
    /// <summary>Opretter mødet og dets mappe under Møder. Kræver samtykke (ConsentMissing) og en titel (Invalid).</summary>
    Task<SaveMeetingResultDto> CreateAsync(Guid userId, NewMeetingDto dto, CancellationToken cancellationToken = default);

    /// <summary>Retter titel og deltagere. Samtykket ændres ikke.</summary>
    Task<SaveMeetingResultDto> UpdateAsync(Guid userId, Guid id, NewMeetingDto dto, CancellationToken cancellationToken = default);

    Task<MeetingDetailsDto?> GetAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Brugerens møder, nyeste først, med lydens størrelse.</summary>
    Task<List<MeetingSummaryDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Oversigten over mødelyd: møderne med lyd og den samlede størrelse. Lyd i papirkurven er ikke med.</summary>
    Task<MeetingAudioOverviewDto> GetAudioOverviewAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Starter optagelsen, eller tager den op igen efter en tabt forbindelse (samme fil, ingen hul). Stopped, når den er stoppet.
    /// </summary>
    Task<RecordingResultDto> StartRecordingAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Pause: ytringen, der var i gang, kommer i PendingSegment og skal transskriberes.</summary>
    Task<RecordingResultDto> PauseRecordingAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<RecordingResultDto> ResumeRecordingAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Optagelsen starter: indlæser modellerne til Tale ind og Tale ud med rollernes kontekstvindue og Hold indlæst, så den første ytring
    /// og det første svar ikke venter på en kold model. En server, der ikke svarer, logges som en advarsel. Samtale indlæses ikke.
    /// </summary>
    Task WarmUpAsync(CancellationToken cancellationToken = default);

    /// <summary>Transskriberer en ytring med rollen Tale ind, gemmer den og finder aktiveringsnavnet.</summary>
    Task<TranscribedSegmentDto> TranscribeSegmentAsync(Guid userId, Guid id, MeetingAudioSegment segment, bool findQuestion = true,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Stopper optagelsen: den sidste ytring transskriberes, lydfilen og Transskription.md får deres rækker i mødets mappe, og mødet
    /// er færdigt. Er api genstartet midt i optagelsen, afsluttes den med det, der nåede at blive gemt.
    /// </summary>
    Task<StopRecordingResultDto> StopRecordingAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Ved opstart: optagelser, der ikke blev stoppet (api genstartede), afsluttes med det, der nåede at blive gemt.</summary>
    Task<int> RecoverInterruptedAsync(CancellationToken cancellationToken = default);

    /// <summary>Stopper optagelser uden lyd siden idleBefore (forbindelsen kom ikke tilbage). Returnerer antallet.</summary>
    Task<int> StopIdleRecordingsAsync(DateTime idleBefore, CancellationToken cancellationToken = default);

    /// <summary>Gemmer længden af optagelserne i gang (statusjobbet hvert minut), så den er kendt, hvis api genstartes midt i et møde.</summary>
    Task<int> SaveLiveDurationsAsync(CancellationToken cancellationToken = default);

    /// <summary>En note. Uden atMs under en optagelse bruges tidspunktet i optagelsen nu.</summary>
    Task<MeetingNoteDto?> AddNoteAsync(Guid userId, Guid id, string text, long? atMs, CancellationToken cancellationToken = default);

    Task<bool> DeleteNoteAsync(Guid userId, Guid id, Guid noteId, CancellationToken cancellationToken = default);

    /// <summary>En markering. Uden atMs under en optagelse bruges tidspunktet i optagelsen nu.</summary>
    Task<MeetingMarkerDto?> AddMarkerAsync(Guid userId, Guid id, MeetingMarkerKind kind, long? atMs, string? text, CancellationToken cancellationToken = default);

    Task<bool> DeleteMarkerAsync(Guid userId, Guid id, Guid markerId, CancellationToken cancellationToken = default);

    /// <summary>Lyden til papirkurven. Mødet og transskriptionen bliver. Recording, mens der optages, og NoAudio uden lyd.</summary>
    Task<MeetingOutcome> DeleteAudioAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Sletter mødet og lægger dets mappe med lyd og transskription i papirkurven. Recording, mens der optages.</summary>
    Task<MeetingOutcome> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Lydfilen til afspilning, eller null (ingen lyd, i papirkurven eller ikke færdig).</summary>
    Task<DocumentFileContentDto?> GetAudioAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Find møde: møder, hvor titlen, en deltager eller transskriptionen passer til søgningen.</summary>
    Task<List<MeetingFoundDto>> FindAsync(Guid userId, string query, int take, CancellationToken cancellationToken = default);

    /// <summary>Hent transskription: mødets afsnit med tidspunkter.</summary>
    Task<MeetingTranscriptDto?> GetTranscriptAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);
}
