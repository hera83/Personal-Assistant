using api.Data;
using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.Connections;
using api.Repositories.AiServers.Dtos;
using api.Repositories.AiServers.Interfaces;
using api.Repositories.AiServers.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.AiServers;

public class AiServerRepository(ApiDbContext dbContext, ConnectionSecretProtector protector) : IAiServerRepository
{
    public Task<List<AiServerDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        dbContext.AiServers.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(AiServerMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<AiServerDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.AiServers.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(AiServerMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<AiServerConnectionDto?> GetConnectionAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.AiServers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return entity is null
            ? null
            : new AiServerConnectionDto
            {
                Id = entity.Id,
                ServerType = entity.ServerType,
                BaseUrl = entity.BaseUrl,
                ApiKey = entity.EncryptedApiKey is null ? null : protector.Unprotect(entity.EncryptedApiKey),
                RequestTimeoutSeconds = entity.RequestTimeoutSeconds,
                IsActive = entity.IsActive,
                AllowModelManagement = entity.AllowModelManagement,
                DetectedCapabilities = entity.DetectedCapabilities
            };
    }

    public Task<List<Guid>> GetActiveIdsAsync(CancellationToken cancellationToken = default) =>
        dbContext.AiServers.AsNoTracking().Where(x => x.IsActive).Select(x => x.Id).ToListAsync(cancellationToken);

    public async Task<AiServerDto> CreateAsync(CreateAiServerDto dto, CancellationToken cancellationToken = default)
    {
        var entity = dto.ToEntity();
        entity.EncryptedApiKey = string.IsNullOrWhiteSpace(dto.ApiKey) ? null : protector.Protect(dto.ApiKey.Trim());
        dbContext.AiServers.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<AiServerDto?> UpdateAsync(Guid id, UpdateAiServerDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.AiServers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        dto.ApplyTo(entity);
        entity.EncryptedApiKey = dto.ApiKeyChange switch
        {
            SecretChange.Replace when !string.IsNullOrWhiteSpace(dto.NewApiKey) => protector.Protect(dto.NewApiKey.Trim()),
            SecretChange.Clear => null,
            _ => entity.EncryptedApiKey
        };
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<bool> UpdateStatusAsync(Guid id, ConnectionStatus status, string? message, string? version, AiServerCapabilities? capabilities,
        CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.AiServers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        entity.LastStatus = status;
        entity.LastStatusMessage = message is { Length: > 2000 } ? message[..2000] : message;
        entity.LastCheckedAt = DateTime.UtcNow;
        if (version is not null)
        {
            entity.Version = version;
        }

        // Kun et svar fra serveren fortæller, hvad den kan. En fejl ændrer ikke det, der blev fundet sidst.
        if (status == ConnectionStatus.Ok)
        {
            entity.DetectedCapabilities = capabilities;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.AiServers.Where(x => x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    public Task<GpuProfileDto?> GetGpuProfileAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.AiServers.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(AiServerMapper.ToGpuProfileExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<GpuProfileDto>> GetGpuProfilesAsync(CancellationToken cancellationToken = default) =>
        dbContext.AiServers.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(AiServerMapper.ToGpuProfileExpression)
            .ToListAsync(cancellationToken);

    public async Task<GpuProfileDto?> UpdateGpuProfileAsync(Guid id, UpdateGpuProfileDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.AiServers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        dbContext.AiServerGpus.RemoveRange(await dbContext.AiServerGpus.Where(x => x.AiServerId == id).ToListAsync(cancellationToken));
        dbContext.AiServerGpus.AddRange(dto.ToGpuEntities(id));
        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetGpuProfileAsync(id, cancellationToken);
    }
}
