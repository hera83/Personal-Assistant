using api.Data;
using api.Infrastructure.Connections;
using api.Repositories.ModelRoles.Dtos;
using api.Repositories.ModelRoles.Interfaces;
using api.Repositories.ModelRoles.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.ModelRoles;

/// <summary>
/// Modelrollerne og rollevalget. Flere managers bruger rollerne (samtale, hukommelse, møder og referater), og managers kalder
/// ikke hinanden, så opslaget ligger her (step 06, Beslutninger). Serverens nøgle dekrypteres som i repositories/AiServers/.
/// </summary>
public class ModelRoleRepository(ApiDbContext dbContext, ConnectionSecretProtector protector) : IModelRoleRepository
{
    public Task<List<ModelRoleDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        dbContext.ModelRoles.AsNoTracking()
            .OrderBy(x => x.Role)
            .Select(ModelRoleMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public async Task<ModelRoleSelectionDto?> GetSelectionAsync(string role, CancellationToken cancellationToken = default)
    {
        var row = await dbContext.ModelRoles.AsNoTracking()
            .Where(x => x.Role == role)
            .Select(x => new
            {
                x.Role,
                x.ContextLength,
                x.KeepAlive,
                x.AiServerModelId,
                ModelName = x.AiServerModel!.Name,
                Server = x.AiServerModel.AiServer!
            })
            .FirstOrDefaultAsync(cancellationToken);
        return row is null
            ? null
            : new ModelRoleSelectionDto
            {
                Role = row.Role,
                AiServerId = row.Server.Id,
                ServerType = row.Server.ServerType,
                BaseUrl = row.Server.BaseUrl,
                ApiKey = row.Server.EncryptedApiKey is null ? null : protector.Unprotect(row.Server.EncryptedApiKey),
                RequestTimeoutSeconds = row.Server.RequestTimeoutSeconds,
                ServerIsActive = row.Server.IsActive,
                ServerCapabilities = row.Server.DetectedCapabilities,
                AiServerModelId = row.AiServerModelId,
                ModelName = row.ModelName,
                ContextLength = row.ContextLength,
                KeepAlive = row.KeepAlive,
                ServerStatus = row.Server.LastStatus
            };
    }

    public async Task<List<ModelRoleDto>> SaveAllAsync(List<SetModelRoleDto> roles, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.ModelRoles.ToListAsync(cancellationToken);
        foreach (var entity in existing.Where(x => roles.All(r => r.Role != x.Role)))
        {
            dbContext.ModelRoles.Remove(entity);
        }

        foreach (var role in roles)
        {
            var entity = existing.FirstOrDefault(x => x.Role == role.Role);
            if (entity is null)
            {
                dbContext.ModelRoles.Add(role.ToEntity());
            }
            else
            {
                role.ApplyTo(entity);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetAllAsync(cancellationToken);
    }

    public Task<bool> IsModelInUseAsync(Guid aiServerModelId, CancellationToken cancellationToken = default) =>
        dbContext.ModelRoles.AnyAsync(x => x.AiServerModelId == aiServerModelId, cancellationToken);

    public Task<bool> IsServerInUseAsync(Guid aiServerId, CancellationToken cancellationToken = default) =>
        dbContext.ModelRoles.AnyAsync(x => x.AiServerModel!.AiServerId == aiServerId, cancellationToken);
}
