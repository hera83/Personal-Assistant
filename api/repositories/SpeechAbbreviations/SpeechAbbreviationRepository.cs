using api.Data;
using api.Repositories.SpeechAbbreviations.Dtos;
using api.Repositories.SpeechAbbreviations.Interfaces;
using api.Repositories.SpeechAbbreviations.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.SpeechAbbreviations;

public class SpeechAbbreviationRepository(ApiDbContext dbContext) : ISpeechAbbreviationRepository
{
    public Task<List<SpeechAbbreviationDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.SpeechAbbreviations.AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.Abbreviation)
            .Select(SpeechAbbreviationMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<SpeechAbbreviationDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        dbContext.SpeechAbbreviations.AsNoTracking()
            .Where(x => x.UserId == userId && x.Id == id)
            .Select(SpeechAbbreviationMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<SaveSpeechAbbreviationResultDto> CreateAsync(Guid userId, SaveSpeechAbbreviationDto dto, CancellationToken cancellationToken = default)
    {
        var entity = dto.ToEntity(userId);
        if (await ExistsAsync(userId, entity.Abbreviation, null, cancellationToken))
        {
            return new SaveSpeechAbbreviationResultDto { Outcome = SaveSpeechAbbreviationOutcome.Conflict };
        }

        dbContext.SpeechAbbreviations.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new SaveSpeechAbbreviationResultDto { Outcome = SaveSpeechAbbreviationOutcome.Success, Abbreviation = entity.ToDto() };
    }

    public async Task<SaveSpeechAbbreviationResultDto> UpdateAsync(Guid userId, Guid id, SaveSpeechAbbreviationDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.SpeechAbbreviations.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id, cancellationToken);
        if (entity is null)
        {
            return new SaveSpeechAbbreviationResultDto { Outcome = SaveSpeechAbbreviationOutcome.NotFound };
        }

        if (await ExistsAsync(userId, SpeechAbbreviationMapper.Compact(dto.Abbreviation), id, cancellationToken))
        {
            return new SaveSpeechAbbreviationResultDto { Outcome = SaveSpeechAbbreviationOutcome.Conflict };
        }

        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new SaveSpeechAbbreviationResultDto { Outcome = SaveSpeechAbbreviationOutcome.Success, Abbreviation = entity.ToDto() };
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.SpeechAbbreviations.Where(x => x.UserId == userId && x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    public Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.SpeechAbbreviations.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);

    // Kolonnen har collation NOCASE, så sammenligningen er uden forskel på store og små bogstaver i databasen.
    private Task<bool> ExistsAsync(Guid userId, string abbreviation, Guid? exceptId, CancellationToken cancellationToken) =>
        dbContext.SpeechAbbreviations.AnyAsync(x => x.UserId == userId && x.Abbreviation == abbreviation && x.Id != exceptId, cancellationToken);
}
