using api.Data;
using api.Repositories.ReadAloudProfiles.Dtos;
using api.Repositories.ReadAloudProfiles.Interfaces;
using api.Repositories.ReadAloudProfiles.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.ReadAloudProfiles;

public class ReadAloudProfileRepository(ApiDbContext dbContext) : IReadAloudProfileRepository
{
    public Task<ReadAloudProfileDto?> GetAsync(Guid userId, Guid documentFileId, CancellationToken cancellationToken = default) =>
        dbContext.ReadAloudProfiles.AsNoTracking()
            .Where(x => x.UserId == userId && x.DocumentFileId == documentFileId)
            .Select(ReadAloudProfileMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<ReadAloudProfileDto?> SaveAsync(Guid userId, Guid documentFileId, SaveReadAloudProfileDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.ReadAloudProfiles.FirstOrDefaultAsync(x => x.UserId == userId && x.DocumentFileId == documentFileId, cancellationToken);
        var created = entity is null;
        if (entity is null)
        {
            // Profilen hører til brugerens eget dokument (også i papirkurven).
            if (!await dbContext.DocumentFiles.AnyAsync(x => x.UserId == userId && x.Id == documentFileId, cancellationToken))
            {
                return null;
            }

            entity = dto.ToEntity(userId, documentFileId);
            dbContext.ReadAloudProfiles.Add(entity);
        }
        else
        {
            dto.ApplyTo(entity);
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException) when (created)
        {
            // To oplæsninger af samme dokument på samme tid: den anden retter den række, den første oprettede.
            dbContext.Entry(entity).State = EntityState.Detached;
            var existing = await dbContext.ReadAloudProfiles.FirstOrDefaultAsync(x => x.UserId == userId && x.DocumentFileId == documentFileId, cancellationToken);
            if (existing is null)
            {
                return null;
            }

            dto.ApplyTo(existing);
            await dbContext.SaveChangesAsync(cancellationToken);
            return existing.ToDto();
        }

        return entity.ToDto();
    }

    public Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.ReadAloudProfiles.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}
