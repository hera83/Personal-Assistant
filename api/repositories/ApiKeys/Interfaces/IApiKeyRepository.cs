using api.Repositories.ApiKeys.Dtos;

namespace api.Repositories.ApiKeys.Interfaces;

public interface IApiKeyRepository
{
    Task<List<ApiKeyDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<ApiKeyDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ApiKeyDto?> GetValidByHashAsync(string keyHash, CancellationToken cancellationToken = default);

    Task<IssuedApiKeyDto> CreateAsync(CreateApiKeyDto dto, CancellationToken cancellationToken = default);

    Task<ApiKeyDto?> UpdateAsync(Guid id, UpdateApiKeyDto dto, CancellationToken cancellationToken = default);

    Task<IssuedApiKeyDto?> RolloverAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
