using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.WebSearchProviders.Dtos;

namespace api.Repositories.WebSearchProviders.Mappers;

public static class WebSearchProviderMapper
{
    public static readonly Expression<Func<WebSearchProvider, WebSearchProviderDto>> ToDtoExpression = x => new WebSearchProviderDto
    {
        Id = x.Id,
        ProviderType = x.ProviderType,
        BaseUrl = x.BaseUrl,
        HasApiKey = x.EncryptedApiKey != null,
        Language = x.Language,
        SafeSearch = x.SafeSearch,
        RequestTimeoutSeconds = x.RequestTimeoutSeconds,
        IsActive = x.IsActive,
        LastStatus = x.LastStatus,
        LastStatusMessage = x.LastStatusMessage,
        LastCheckedAt = x.LastCheckedAt,
        Version = x.Version,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<WebSearchProvider, WebSearchProviderDto> CompiledToDto = ToDtoExpression.Compile();

    public static WebSearchProviderDto ToDto(this WebSearchProvider entity) => CompiledToDto(entity);

    /// <summary>Alt undtagen nøglen, som repositoriet krypterer. Skifter typen eller adressen, glemmes den seneste status.</summary>
    public static void ApplyTo(this SaveWebSearchProviderDto dto, WebSearchProvider entity)
    {
        if (!string.Equals(entity.ProviderType, dto.ProviderType, StringComparison.Ordinal) || !string.Equals(entity.BaseUrl, dto.BaseUrl, StringComparison.Ordinal))
        {
            entity.LastStatus = ConnectionStatus.Unknown;
            entity.LastStatusMessage = null;
            entity.LastCheckedAt = null;
            entity.Version = null;
        }

        entity.ProviderType = dto.ProviderType;
        entity.BaseUrl = dto.BaseUrl;
        entity.Language = dto.Language;
        entity.SafeSearch = dto.SafeSearch;
        entity.RequestTimeoutSeconds = dto.RequestTimeoutSeconds;
        entity.IsActive = dto.IsActive;
    }
}
