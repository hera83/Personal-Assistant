using api.Data;
using api.Data.Models;
using api.Repositories.ToolPermissions.Dtos;
using api.Repositories.ToolPermissions.Interfaces;
using api.Repositories.ToolPermissions.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.ToolPermissions;

public class ToolPermissionRepository(ApiDbContext dbContext) : IToolPermissionRepository
{
    public Task<List<ToolPermissionDto>> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.ToolPermissions.AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.ToolName)
            .Select(ToolPermissionMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task SetForUserAsync(Guid userId, List<SetToolPermissionDto> permissions, CancellationToken cancellationToken = default) =>
        SetAsync(userId, permissions, cancellationToken);

    public Task<List<string>> GetDisabledForAllAsync(CancellationToken cancellationToken = default) =>
        dbContext.ToolPermissions.AsNoTracking()
            .Where(x => x.UserId == null && x.Mode == ToolPermissionMode.Off)
            .OrderBy(x => x.ToolName)
            .Select(x => x.ToolName)
            .ToListAsync(cancellationToken);

    public Task SetDisabledForAllAsync(List<SetToolPolicyDto> policies, CancellationToken cancellationToken = default) =>
        SetAsync(null, policies.Select(x => new SetToolPermissionDto { ToolName = x.ToolName, Mode = x.DisabledForAll ? ToolPermissionMode.Off : null }).ToList(),
            cancellationToken);

    public async Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.ToolPermissions.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);

    /// <summary>Opretter, retter eller fjerner rækkerne for brugeren (eller for alle, når userId er null) i én gemning.</summary>
    private async Task SetAsync(Guid? userId, List<SetToolPermissionDto> permissions, CancellationToken cancellationToken)
    {
        var names = permissions.Select(x => x.ToolName).ToList();
        var existing = await dbContext.ToolPermissions
            .Where(x => x.UserId == userId && names.Contains(x.ToolName))
            .ToDictionaryAsync(x => x.ToolName, cancellationToken);

        foreach (var permission in permissions)
        {
            existing.TryGetValue(permission.ToolName, out var entity);
            if (permission.Mode is not { } mode)
            {
                if (entity is not null)
                {
                    dbContext.ToolPermissions.Remove(entity);
                }
            }
            else if (entity is null)
            {
                dbContext.ToolPermissions.Add(permission.ToEntity(userId, mode));
            }
            else
            {
                permission.ApplyTo(entity, mode);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
