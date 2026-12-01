using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.AiServers.Dtos;

namespace api.Repositories.AiServers.Mappers;

public static class AiServerMapper
{
    public static readonly Expression<Func<AiServer, AiServerDto>> ToDtoExpression = x => new AiServerDto
    {
        Id = x.Id,
        Name = x.Name,
        ServerType = x.ServerType,
        BaseUrl = x.BaseUrl,
        HasApiKey = x.EncryptedApiKey != null,
        RequestTimeoutSeconds = x.RequestTimeoutSeconds,
        IsActive = x.IsActive,
        AllowModelManagement = x.AllowModelManagement,
        LastStatus = x.LastStatus,
        LastStatusMessage = x.LastStatusMessage,
        LastCheckedAt = x.LastCheckedAt,
        Version = x.Version,
        DetectedCapabilities = x.DetectedCapabilities,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<AiServer, AiServerDto> CompiledToDto = ToDtoExpression.Compile();

    public static AiServerDto ToDto(this AiServer entity) => CompiledToDto(entity);

    /// <summary>EncryptedApiKey sættes af repositoriet, som ejer krypteringen.</summary>
    public static AiServer ToEntity(this CreateAiServerDto dto) => new()
    {
        Name = dto.Name.Trim(),
        ServerType = dto.ServerType,
        BaseUrl = dto.BaseUrl.Trim().TrimEnd('/'),
        RequestTimeoutSeconds = dto.RequestTimeoutSeconds,
        IsActive = dto.IsActive,
        AllowModelManagement = dto.AllowModelManagement
    };

    public static readonly Expression<Func<AiServer, GpuProfileDto>> ToGpuProfileExpression = x => new GpuProfileDto
    {
        AiServerId = x.Id,
        ServerName = x.Name,
        Gpus = x.Gpus.OrderBy(g => g.SortOrder).Select(g => new GpuDto { Name = g.Name, VramBytes = g.VramBytes }).ToList(),
        ReservedVramBytes = x.ReservedVramBytes,
        KvCacheType = x.KvCacheType,
        ParallelRequests = x.ParallelRequests,
        SafetyMarginPercent = x.SafetyMarginPercent
    };

    public static void ApplyTo(this UpdateGpuProfileDto dto, AiServer entity)
    {
        entity.ReservedVramBytes = Math.Max(0, dto.ReservedVramBytes);
        entity.KvCacheType = dto.KvCacheType;
        entity.ParallelRequests = Math.Max(1, dto.ParallelRequests);
        entity.SafetyMarginPercent = Math.Clamp(dto.SafetyMarginPercent, 0, 50);
    }

    /// <summary>GPU'erne som nye rækker. De tilføjes eksplicit, fordi en række med et færdigt id ellers opfattes som eksisterende.</summary>
    public static List<AiServerGpu> ToGpuEntities(this UpdateGpuProfileDto dto, Guid aiServerId) =>
        dto.Gpus
            .Where(x => !string.IsNullOrWhiteSpace(x.Name) && x.VramBytes > 0)
            .Select((x, i) => new AiServerGpu { AiServerId = aiServerId, Name = x.Name.Trim(), VramBytes = x.VramBytes, SortOrder = i })
            .ToList();

    public static void ApplyTo(this UpdateAiServerDto dto, AiServer entity)
    {
        var baseUrl = dto.BaseUrl.Trim().TrimEnd('/');
        if (entity.ServerType != dto.ServerType || entity.BaseUrl != baseUrl)
        {
            // Det, den gamle adresse eller type kunne, gælder ikke længere. Næste Test forbindelse finder det igen.
            entity.DetectedCapabilities = null;
        }

        entity.Name = dto.Name.Trim();
        entity.ServerType = dto.ServerType;
        entity.BaseUrl = baseUrl;
        entity.RequestTimeoutSeconds = dto.RequestTimeoutSeconds;
        entity.IsActive = dto.IsActive;
        entity.AllowModelManagement = dto.AllowModelManagement;
    }
}
