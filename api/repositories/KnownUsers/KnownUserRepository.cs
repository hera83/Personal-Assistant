using api.Data;
using api.Data.Models;
using api.Repositories.KnownUsers.Dtos;
using api.Repositories.KnownUsers.Interfaces;
using api.Repositories.KnownUsers.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.KnownUsers;

/// <summary>Brugerne, api har set, og deres rolle (step 19). Ajourføres af login-håndteringen, når en bruger er ny eller har skiftet rolle.</summary>
public class KnownUserRepository(ApiDbContext dbContext) : IKnownUserRepository
{
    public async Task RecordAsync(Guid userId, bool isAdmin, DateTime seenAt, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.KnownUsers.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        if (entity is null)
        {
            dbContext.KnownUsers.Add(new KnownUser { UserId = userId, IsAdmin = isAdmin, LastSeenAt = seenAt });
        }
        else
        {
            entity.IsAdmin = isAdmin;
            entity.LastSeenAt = seenAt;
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException) when (entity is null)
        {
            // To kald fra samme bruger på samme tid: den anden række findes allerede (unikt UserId). Det er nok, at én af dem er gemt.
        }
    }

    public Task<KnownUserDto?> GetAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.KnownUsers.AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(KnownUserMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<Guid>> GetAdminIdsAsync(CancellationToken cancellationToken = default) =>
        dbContext.KnownUsers.AsNoTracking()
            .Where(x => x.IsAdmin)
            .Select(x => x.UserId)
            .ToListAsync(cancellationToken);

    public Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.KnownUsers.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}
