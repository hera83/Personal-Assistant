using api.Repositories.SpeechAbbreviations.Dtos;

namespace api.Repositories.SpeechAbbreviations.Interfaces;

/// <summary>Brugerens egne forkortelser til oplæsning (step 58).</summary>
public interface ISpeechAbbreviationRepository
{
    /// <summary>Brugerens forkortelser sorteret efter forkortelsen.</summary>
    Task<List<SpeechAbbreviationDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<SpeechAbbreviationDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Conflict, når brugeren allerede har forkortelsen (uden forskel på store og små bogstaver).</summary>
    Task<SaveSpeechAbbreviationResultDto> CreateAsync(Guid userId, SaveSpeechAbbreviationDto dto, CancellationToken cancellationToken = default);

    /// <summary>NotFound, når den ikke findes, og Conflict, når den nye stavemåde er en anden af brugerens forkortelser.</summary>
    Task<SaveSpeechAbbreviationResultDto> UpdateAsync(Guid userId, Guid id, SaveSpeechAbbreviationDto dto, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
