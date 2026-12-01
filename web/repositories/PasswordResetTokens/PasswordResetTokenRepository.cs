using web.Data;
using web.Repositories.PasswordResetTokens.Dtos;
using web.Repositories.PasswordResetTokens.Interfaces;
using web.Repositories.PasswordResetTokens.Mappers;
using Microsoft.EntityFrameworkCore;

namespace web.Repositories.PasswordResetTokens;

/// <summary>
/// Engangs-tokens til Glemt adgangskode? (step 20) i tabellen PasswordResetTokens. Kun tokenets SHA-256 gemmes. Et token kan bruges én gang og kun,
/// til det udløber. Tokens slettes med brugeren (cascade).
/// </summary>
public class PasswordResetTokenRepository(WebDbContext dbContext) : IPasswordResetTokenRepository
{
    public async Task<PasswordResetTokenDto> CreateAsync(CreatePasswordResetTokenDto dto, CancellationToken cancellationToken = default)
    {
        var entity = dto.ToEntity();
        dbContext.PasswordResetTokens.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public Task<PasswordResetTokenDto?> GetValidAsync(string tokenHash, DateTime nowUtc, CancellationToken cancellationToken = default) =>
        dbContext.PasswordResetTokens.AsNoTracking()
            .Where(x => x.TokenHash == tokenHash && x.UsedAt == null && x.ExpiresAt > nowUtc)
            .Select(PasswordResetTokenMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> UseAsync(Guid id, DateTime nowUtc, CancellationToken cancellationToken = default) =>
        await dbContext.PasswordResetTokens.Where(x => x.Id == id && x.UsedAt == null && x.ExpiresAt > nowUtc)
            .ExecuteUpdateAsync(x => x.SetProperty(t => t.UsedAt, nowUtc).SetProperty(t => t.UpdatedAt, nowUtc), cancellationToken) == 1;

    public Task<int> InvalidateAllForUserAsync(Guid userId, DateTime nowUtc, CancellationToken cancellationToken = default) =>
        dbContext.PasswordResetTokens.Where(x => x.UserId == userId && x.UsedAt == null)
            .ExecuteUpdateAsync(x => x.SetProperty(t => t.UsedAt, nowUtc).SetProperty(t => t.UpdatedAt, nowUtc), cancellationToken);

    public Task<bool> AnyCreatedSinceAsync(Guid userId, DateTime sinceUtc, CancellationToken cancellationToken = default) =>
        dbContext.PasswordResetTokens.AnyAsync(x => x.UserId == userId && x.CreatedAt >= sinceUtc, cancellationToken);

    public Task<int> DeleteExpiredAsync(DateTime beforeUtc, CancellationToken cancellationToken = default) =>
        dbContext.PasswordResetTokens.Where(x => x.ExpiresAt < beforeUtc || x.UsedAt < beforeUtc).ExecuteDeleteAsync(cancellationToken);
}
