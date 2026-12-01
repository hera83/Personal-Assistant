using api.Data.Models;
using api.Repositories.MeetingReports.Dtos;

namespace api.Repositories.MeetingReports.Interfaces;

/// <summary>Mødereferaterne med deres punkter (step 16). Bruger-ejet: alle metoder med userId filtrerer på den.</summary>
public interface IMeetingReportRepository
{
    Task<MeetingReportDto?> GetByMeetingAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default);

    /// <summary>Opretter referatet med status, eller giver det, der findes (to kald samtidig giver ét referat). null, når mødet ikke findes.</summary>
    Task<MeetingReportDto?> EnsureAsync(Guid userId, Guid meetingId, MeetingReportStatus status, CancellationToken cancellationToken = default);

    /// <summary>Stoppede møder uden referat (eller med et referat, der kun har forslagene fra mødet) på tværs af brugere, ældste først (baggrundsjobbet).</summary>
    Task<List<MeetingWithoutReportDto>> GetStoppedMeetingsWithoutReportAsync(int take, CancellationToken cancellationToken = default);

    /// <summary>Møder, der optager (ikke pause), på tværs af brugere, med hvor langt forslagene er fundet (step 17).</summary>
    Task<List<LiveMeetingDto>> GetLiveMeetingsAsync(CancellationToken cancellationToken = default);

    /// <summary>Mødets forslag under mødet (beslutningerne) med status, i den rækkefølge, de blev fundet (step 17).</summary>
    Task<List<MeetingReportItemDto>> GetLiveItemsAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default);

    /// <summary>Et forslag under mødet med mødet og referatets status. null, når det ikke findes, eller det ikke er et forslag.</summary>
    Task<LiveItemDto?> GetLiveItemAsync(Guid userId, Guid itemId, CancellationToken cancellationToken = default);

    /// <summary>Nye forslag under mødet sidst i referatet (som har status Live). Giver de gemte punkter, eller ingen, når referatet ikke findes.</summary>
    Task<List<MeetingReportItemDto>> AddLiveItemsAsync(Guid userId, Guid meetingId, IReadOnlyList<SaveMeetingReportItemDto> items,
        CancellationToken cancellationToken = default);

    /// <summary>Bekræfter (og gør besluttet) eller afviser et forslag under mødet, evt. med ny tekst. null, når det ikke findes.</summary>
    Task<MeetingReportItemDto?> UpdateLiveItemAsync(Guid userId, Guid itemId, LiveSuggestionStatus status, string? text,
        CancellationToken cancellationToken = default);

    /// <summary>Hvor langt i optagelsen forslagene er fundet, og hvornår (step 17).</summary>
    Task<bool> SetLiveExtractedAsync(Guid userId, Guid meetingId, long extractedMs, DateTime extractedAt, CancellationToken cancellationToken = default);

    /// <summary>
    /// Det ældste referat i kø på tværs af brugere, hvis mødet ikke står i kø til eller er ved at blive transskriberet igen (baggrundsjobbet).
    /// </summary>
    Task<PendingMeetingReportDto?> GetNextPendingAsync(CancellationToken cancellationToken = default);

    /// <summary>Sætter status og fejlen (null rydder den). false, når referatet ikke findes.</summary>
    Task<bool> SetStatusAsync(Guid userId, Guid meetingId, MeetingReportStatus status, string? error, CancellationToken cancellationToken = default);

    /// <summary>Gemmer et nyt referat fra modellen: resuméet og punkterne erstattes, og det er et udkast igen (Ready). Bekræftede og afviste forslag fra mødet bliver.</summary>
    Task<MeetingReportDto?> SaveGeneratedAsync(Guid userId, Guid meetingId, GeneratedMeetingReportDto dto, CancellationToken cancellationToken = default);

    /// <summary>Brugerens rettelse af resuméet og hovedpunkterne. Et referat uden indhold (Empty eller Failed) bliver Ready.</summary>
    Task<MeetingReportDto?> UpdateSummaryAsync(Guid userId, Guid meetingId, string summary, IReadOnlyList<string> keyPoints,
        CancellationToken cancellationToken = default);

    /// <summary>Brugerens rettelse af beslutningerne eller de åbne spørgsmål: punkterne af den type erstattes i listens rækkefølge.</summary>
    Task<MeetingReportDto?> ReplaceItemsAsync(Guid userId, Guid meetingId, MeetingReportItemKind kind, IReadOnlyList<SaveMeetingReportItemDto> items,
        CancellationToken cancellationToken = default);

    /// <summary>Gennemset (et tidspunkt) eller et udkast igen (null).</summary>
    Task<MeetingReportDto?> SetReviewedAsync(Guid userId, Guid meetingId, DateTime? reviewedAt, CancellationToken cancellationToken = default);

    /// <summary>Referat.md i mødets mappe, skrevet ud fra referatet, som det var ved writtenAt (referatets UpdatedAt).</summary>
    Task<bool> SetReportFileAsync(Guid userId, Guid meetingId, Guid? fileId, DateTime writtenAt, CancellationToken cancellationToken = default);

    /// <summary>Færdige referater, der er ændret, siden Referat.md blev skrevet, og ikke er ændret efter changedBefore (baggrundsjobbet).</summary>
    Task<List<OutdatedReportFileDto>> GetOutdatedFilesAsync(DateTime changedBefore, int take, CancellationToken cancellationToken = default);

    /// <summary>Referatet er ændret (fx en opgave), så Referat.md skrives igen.</summary>
    Task<bool> TouchAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default);

    /// <summary>Ved opstart: referater, der var ved at blive lavet, da api stoppede, kommer i kø igen. Returnerer antallet.</summary>
    Task<int> ResetGeneratingAsync(CancellationToken cancellationToken = default);

    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
