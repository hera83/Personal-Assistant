using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.ApiKeys.Dtos;

namespace api.Repositories.ApiKeys.Mappers;

public static class ApiKeyMapper
{
    public static readonly Expression<Func<ApiKey, ApiKeyDto>> ToDtoExpression = x => new ApiKeyDto
    {
        Id = x.Id,
        Name = x.Name,
        KeyPreview = x.KeyPreview,
        IsActive = x.IsActive,
        CanActOnBehalfOfUsers = x.CanActOnBehalfOfUsers,
        ContactName = x.ContactName,
        ContactNote = x.ContactNote,
        ExpiresAt = x.ExpiresAt,
        RolledOverAt = x.RolledOverAt,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<ApiKey, ApiKeyDto> CompiledToDto = ToDtoExpression.Compile();

    public static ApiKeyDto ToDto(this ApiKey entity) => CompiledToDto(entity);

    public static ApiKey ToEntity(this CreateApiKeyDto dto, string keyHash, string keyPreview) => new()
    {
        Name = dto.Name.Trim(),
        KeyHash = keyHash,
        KeyPreview = keyPreview,
        IsActive = true,
        CanActOnBehalfOfUsers = dto.CanActOnBehalfOfUsers,
        ContactName = dto.ContactName,
        ContactNote = dto.ContactNote,
        ExpiresAt = dto.ExpiresAt
    };

    public static void ApplyTo(this UpdateApiKeyDto dto, ApiKey entity)
    {
        entity.Name = dto.Name.Trim();
        entity.IsActive = dto.IsActive;
        entity.CanActOnBehalfOfUsers = dto.CanActOnBehalfOfUsers;
        entity.ContactName = dto.ContactName;
        entity.ContactNote = dto.ContactNote;
        entity.ExpiresAt = dto.ExpiresAt;
    }
}
