using api.Repositories.TranscriptSegments.Dtos;

namespace api.Repositories.TranscriptSegments.Interfaces;

/// <summary>Mødernes transskription (step 15). Bruger-ejet: alle metoder filtrerer på brugeren.</summary>
public interface ITranscriptSegmentRepository
{
    /// <summary>Gemmer et afsnit (teksten afkortes til 4000 tegn). null, hvis mødet ikke tilhører brugeren.</summary>
    Task<TranscriptSegmentDto?> AddAsync(Guid userId, CreateTranscriptSegmentDto dto, CancellationToken cancellationToken = default);

    /// <summary>Mødets transskription i rækkefølge. Tom for en anden brugers møde.</summary>
    /// <summary>
    /// Transskribér igen (step 16): deltagernes afsnit erstattes af de nye i ét hug, og assistentens svar bliver. false, når mødet ikke findes.
    /// </summary>
    Task<bool> ReplaceParticipantSegmentsAsync(Guid userId, Guid meetingId, IReadOnlyList<CreateTranscriptSegmentDto> segments,
        CancellationToken cancellationToken = default);

    Task<List<TranscriptSegmentDto>> GetForMeetingAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default);

    /// <summary>Møder, hvor transskriptionen indeholder et af ordene: bedste afsnit pr. møde, flest ord først.</summary>
    Task<List<TranscriptHitDto>> SearchAsync(Guid userId, IReadOnlyList<string> words, int take, CancellationToken cancellationToken = default);

    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
