using api.Data;
using api.Data.Models;
using api.Infrastructure.Connections;
using api.Repositories.McpServers.Dtos;
using api.Repositories.McpServers.Interfaces;
using api.Repositories.McpServers.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.McpServers;

/// <summary>
/// Eksterne MCP-servere og deres værktøjer (værktøjerne ejes af serveren, repositories.md regel 4). Tokenet krypteres med
/// ConnectionSecretProtector og forlader kun repositoriet dekrypteret i GetConnectionAsync og GetCallTargetAsync (connections.md regel 2-4).
/// </summary>
public class McpServerRepository(ApiDbContext dbContext, ConnectionSecretProtector protector) : IMcpServerRepository
{
    /// <summary>Så mange værktøjer gemmes højst pr. server.</summary>
    public const int MaxTools = 200;

    public Task<List<McpServerDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        dbContext.McpServers.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(McpServerMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<McpServerDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.McpServers.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(McpServerMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken cancellationToken = default) =>
        dbContext.McpServers.AnyAsync(x => x.Name == name.Trim() && (exceptId == null || x.Id != exceptId), cancellationToken);

    public async Task<McpServerDto> CreateAsync(CreateMcpServerDto dto, CancellationToken cancellationToken = default)
    {
        var entity = dto.ToEntity();
        entity.EncryptedApiKey = string.IsNullOrWhiteSpace(dto.ApiKey) ? null : protector.Protect(dto.ApiKey.Trim());
        dbContext.McpServers.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<McpServerDto?> UpdateAsync(Guid id, UpdateMcpServerDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.McpServers.Include(x => x.Tools).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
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

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.McpServers.Where(x => x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<McpServerConnectionDto?> GetConnectionAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.McpServers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return entity is null ? null : ToConnection(entity);
    }

    public Task<List<Guid>> GetActiveIdsAsync(CancellationToken cancellationToken = default) =>
        dbContext.McpServers.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).Select(x => x.Id).ToListAsync(cancellationToken);

    public async Task<bool> UpdateStatusAsync(Guid id, ConnectionStatus status, string? message, string? serverName, string? version,
        CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.McpServers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        entity.LastStatus = status;
        entity.LastStatusMessage = message is { Length: > 2000 } ? message[..2000] : message;
        entity.LastCheckedAt = DateTime.UtcNow;
        if (status == ConnectionStatus.Ok)
        {
            entity.ServerName = serverName is { Length: > 200 } ? serverName[..200] : serverName;
            entity.Version = version is { Length: > 100 } ? version[..100] : version;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<SyncMcpToolsResultDto?> SyncToolsAsync(Guid id, List<McpToolDefinitionDto> tools, CancellationToken cancellationToken = default)
    {
        var server = await dbContext.McpServers.Include(x => x.Tools).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (server is null)
        {
            return null;
        }

        var incoming = tools.Where(x => !string.IsNullOrWhiteSpace(x.Name) && x.Name.Length <= 200)
            .DistinctBy(x => x.Name, StringComparer.Ordinal)
            .ToList();
        var result = new SyncMcpToolsResultDto { Truncated = incoming.Count > MaxTools, Limit = MaxTools };
        incoming = incoming.Take(MaxTools).ToList();
        result.Total = incoming.Count;

        var existing = server.Tools.ToDictionary(x => x.Name, StringComparer.Ordinal);
        var added = new List<McpServerTool>();
        foreach (var definition in incoming)
        {
            if (!existing.TryGetValue(definition.Name, out var tool))
            {
                added.Add(definition.ToToolEntity(server.Id));
                result.Added++;
                continue;
            }

            tool.IsAvailable = true;
            if (!string.Equals(tool.DefinitionHash, definition.DefinitionHash(), StringComparison.Ordinal))
            {
                definition.ApplyTo(tool);
                if (tool.IsEnabled)
                {
                    tool.IsEnabled = false;
                    tool.ChangedByServer = true;
                    result.Disabled++;
                }
            }
            else
            {
                tool.ReadOnlyHint = definition.ReadOnlyHint;
            }
        }

        var names = incoming.Select(x => x.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var tool in server.Tools.Where(x => x.IsAvailable && !names.Contains(x.Name)))
        {
            tool.IsAvailable = false;
            result.Removed++;
        }

        // Nye rækker har allerede et id (UUIDv7 fra EntityBase), så de tilføjes med AddRange og ikke via navigationen.
        dbContext.McpServerTools.AddRange(added);
        await dbContext.SaveChangesAsync(cancellationToken);
        return result;
    }

    public async Task<List<McpServerToolDto>?> GetToolsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!await dbContext.McpServers.AnyAsync(x => x.Id == id, cancellationToken))
        {
            return null;
        }

        return await dbContext.McpServerTools.AsNoTracking()
            .Where(x => x.McpServerId == id)
            .OrderByDescending(x => x.IsAvailable)
            .ThenBy(x => x.Name)
            .Select(McpServerMapper.ToToolDtoExpression)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<McpServerToolDto>?> UpdateToolsAsync(Guid id, List<UpdateMcpToolDto> tools, CancellationToken cancellationToken = default)
    {
        var server = await dbContext.McpServers.Include(x => x.Tools).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (server is null)
        {
            return null;
        }

        var changes = tools.GroupBy(x => x.ToolId).ToDictionary(x => x.Key, x => x.Last());
        foreach (var tool in server.Tools)
        {
            if (!changes.TryGetValue(tool.Id, out var change))
            {
                continue;
            }

            if (change.IsEnabled && !tool.IsEnabled)
            {
                // Administratoren har set den ændrede beskrivelse og aktiveret værktøjet igen.
                tool.ChangedByServer = false;
            }

            tool.IsEnabled = change.IsEnabled;
            tool.IsReadOnly = change.IsReadOnly;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetToolsAsync(id, cancellationToken);
    }

    public Task<List<EnabledMcpToolDto>> GetEnabledToolsAsync(CancellationToken cancellationToken = default) =>
        dbContext.McpServerTools.AsNoTracking()
            .Where(x => x.IsEnabled && x.IsAvailable && x.McpServer!.IsActive)
            .OrderBy(x => x.McpServer!.Name)
            .ThenBy(x => x.Name)
            .Select(McpServerMapper.ToEnabledToolDtoExpression)
            .ToListAsync(cancellationToken);

    public async Task<McpToolCallTargetDto?> GetCallTargetAsync(Guid toolId, CancellationToken cancellationToken = default)
    {
        var tool = await dbContext.McpServerTools.AsNoTracking()
            .Include(x => x.McpServer)
            .FirstOrDefaultAsync(x => x.Id == toolId && x.IsEnabled && x.IsAvailable && x.McpServer!.IsActive, cancellationToken);
        return tool is null ? null : new McpToolCallTargetDto { Connection = ToConnection(tool.McpServer!), ToolName = tool.Name };
    }

    private McpServerConnectionDto ToConnection(McpServer entity) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        BaseUrl = entity.BaseUrl,
        ApiKey = entity.EncryptedApiKey is null ? null : protector.Unprotect(entity.EncryptedApiKey),
        RequestTimeoutSeconds = entity.RequestTimeoutSeconds,
        IsActive = entity.IsActive
    };
}
