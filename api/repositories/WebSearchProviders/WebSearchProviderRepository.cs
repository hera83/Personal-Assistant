using api.Data;
using api.Data.Models;
using api.Infrastructure.Connections;
using api.Repositories.WebSearchProviders.Dtos;
using api.Repositories.WebSearchProviders.Interfaces;
using api.Repositories.WebSearchProviders.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.WebSearchProviders;

/// <summary>
/// Søgetjenesten til websøgning. Der er højst én række, som gemmes eller opdateres med SaveAsync. Nøglen krypteres med
/// ConnectionSecretProtector og forlader kun repositoriet dekrypteret i GetConnectionAsync (connections.md regel 2-4).
/// </summary>
public class WebSearchProviderRepository(ApiDbContext dbContext, ConnectionSecretProtector protector) : IWebSearchProviderRepository
{
    public Task<WebSearchProviderDto?> GetAsync(CancellationToken cancellationToken = default) =>
        dbContext.WebSearchProviders.AsNoTracking()
            .OrderBy(x => x.CreatedAt)
            .Select(WebSearchProviderMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<WebSearchProviderDto> SaveAsync(SaveWebSearchProviderDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.WebSearchProviders.OrderBy(x => x.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        if (entity is null)
        {
            entity = new WebSearchProvider();
            dbContext.WebSearchProviders.Add(entity);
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

    public async Task<bool> DeleteAsync(CancellationToken cancellationToken = default) =>
        await dbContext.WebSearchProviders.ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<WebSearchConnectionDto?> GetConnectionAsync(CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.WebSearchProviders.AsNoTracking().OrderBy(x => x.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        return entity is null
            ? null
            : new WebSearchConnectionDto
            {
                Id = entity.Id,
                ProviderType = entity.ProviderType,
                BaseUrl = entity.BaseUrl,
                ApiKey = entity.EncryptedApiKey is null ? null : protector.Unprotect(entity.EncryptedApiKey),
                Language = entity.Language,
                SafeSearch = entity.SafeSearch,
                RequestTimeoutSeconds = entity.RequestTimeoutSeconds,
                IsActive = entity.IsActive
            };
    }

    public async Task<bool> UpdateStatusAsync(ConnectionStatus status, string? message, string? version, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.WebSearchProviders.OrderBy(x => x.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        if (entity is null)
        {
            return false;
        }

        entity.LastStatus = status;
        entity.LastStatusMessage = message is { Length: > 2000 } ? message[..2000] : message;
        entity.LastCheckedAt = DateTime.UtcNow;
        if (version is not null)
        {
            entity.Version = version.Length > 100 ? version[..100] : version;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
