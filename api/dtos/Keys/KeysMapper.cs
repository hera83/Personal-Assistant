using api.Repositories.ApiKeys.Dtos;

namespace api.Dtos.Keys;

public static class KeysMapper
{
    public static List<GetAllKeysResponseDto> ToGetAllKeysResponseDtos(this List<ApiKeyDto> keys) =>
        keys.Select(x => new GetAllKeysResponseDto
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
        }).ToList();

    public static GetByIdKeysResponseDto ToGetByIdKeysResponseDto(this ApiKeyDto dto) => new()
    {
        Id = dto.Id,
        Name = dto.Name,
        KeyPreview = dto.KeyPreview,
        IsActive = dto.IsActive,
        CanActOnBehalfOfUsers = dto.CanActOnBehalfOfUsers,
        ContactName = dto.ContactName,
        ContactNote = dto.ContactNote,
        ExpiresAt = dto.ExpiresAt,
        RolledOverAt = dto.RolledOverAt,
        CreatedAt = dto.CreatedAt,
        UpdatedAt = dto.UpdatedAt
    };

    public static CreateApiKeyDto ToCreateApiKeyDto(this CreateKeysRequestDto request) => new()
    {
        Name = request.Name,
        CanActOnBehalfOfUsers = request.CanActOnBehalfOfUsers,
        ContactName = request.ContactName,
        ContactNote = request.ContactNote,
        ExpiresAt = request.ExpiresAt
    };

    public static CreateKeysResponseDto ToCreateKeysResponseDto(this IssuedApiKeyDto issued) => new()
    {
        Id = issued.ApiKey.Id,
        Name = issued.ApiKey.Name,
        Key = issued.RawKey,
        KeyPreview = issued.ApiKey.KeyPreview,
        IsActive = issued.ApiKey.IsActive,
        CanActOnBehalfOfUsers = issued.ApiKey.CanActOnBehalfOfUsers,
        ContactName = issued.ApiKey.ContactName,
        ContactNote = issued.ApiKey.ContactNote,
        ExpiresAt = issued.ApiKey.ExpiresAt,
        CreatedAt = issued.ApiKey.CreatedAt
    };

    public static UpdateApiKeyDto ToUpdateApiKeyDto(this UpdateKeysRequestDto request) => new()
    {
        Name = request.Name,
        IsActive = request.IsActive,
        CanActOnBehalfOfUsers = request.CanActOnBehalfOfUsers,
        ContactName = request.ContactName,
        ContactNote = request.ContactNote,
        ExpiresAt = request.ExpiresAt
    };

    public static UpdateKeysResponseDto ToUpdateKeysResponseDto(this ApiKeyDto dto) => new()
    {
        Id = dto.Id,
        Name = dto.Name,
        KeyPreview = dto.KeyPreview,
        IsActive = dto.IsActive,
        CanActOnBehalfOfUsers = dto.CanActOnBehalfOfUsers,
        ContactName = dto.ContactName,
        ContactNote = dto.ContactNote,
        ExpiresAt = dto.ExpiresAt,
        RolledOverAt = dto.RolledOverAt,
        CreatedAt = dto.CreatedAt,
        UpdatedAt = dto.UpdatedAt
    };

    public static RolloverKeysResponseDto ToRolloverKeysResponseDto(this IssuedApiKeyDto issued) => new()
    {
        Id = issued.ApiKey.Id,
        Name = issued.ApiKey.Name,
        Key = issued.RawKey,
        KeyPreview = issued.ApiKey.KeyPreview,
        RolledOverAt = issued.ApiKey.RolledOverAt
    };
}
