using api.Data.Models;
using api.Infrastructure.Connections;
using api.Managers.Connections.Dtos;
using api.Repositories.WebSearchProviders.Dtos;

namespace api.Dtos.WebSearch;

public static class WebSearchMapper
{
    public static GetWebSearchResponseDto ToGetWebSearchResponseDto(this WebSearchProviderDto? provider) => new()
    {
        Provider = provider?.ToItemDto(),
        ProviderTypes = WebSearchProviderTypes.All.Select(x => new ProviderTypeItemDto { Type = x, DisplayName = WebSearchProviderTypes.DisplayName(x) }).ToList()
    };

    public static SaveWebSearchResponseDto ToSaveWebSearchResponseDto(this WebSearchProviderDto provider) => new() { Provider = provider.ToItemDto() };

    /// <summary>Adressen er allerede godkendt og gjort ensartet med ConnectionAddress.</summary>
    public static SaveWebSearchProviderDto ToSaveWebSearchProviderDto(this SaveWebSearchRequestDto request, string normalizedBaseUrl) => new()
    {
        ProviderType = request.ProviderType,
        BaseUrl = normalizedBaseUrl,
        ApiKeyChange = Enum.Parse<SecretChange>(request.ApiKeyChange),
        NewApiKey = request.NewApiKey,
        Language = request.Language,
        SafeSearch = Enum.Parse<WebSearchSafeSearch>(request.SafeSearch),
        RequestTimeoutSeconds = request.RequestTimeoutSeconds,
        IsActive = request.IsActive
    };

    public static TestWebSearchResponseDto ToTestWebSearchResponseDto(this ConnectionTestResultDto result) => new()
    {
        Ok = result.Ok,
        Message = result.Message,
        Version = result.Version,
        CheckedAt = result.CheckedAt
    };

    private static WebSearchProviderItemDto ToItemDto(this WebSearchProviderDto provider) => new()
    {
        Id = provider.Id,
        ProviderType = provider.ProviderType,
        BaseUrl = provider.BaseUrl,
        HasApiKey = provider.HasApiKey,
        Language = provider.Language,
        SafeSearch = provider.SafeSearch.ToString(),
        RequestTimeoutSeconds = provider.RequestTimeoutSeconds,
        IsActive = provider.IsActive,
        LastStatus = provider.LastStatus.ToString(),
        LastStatusMessage = provider.LastStatusMessage,
        LastCheckedAt = provider.LastCheckedAt,
        Version = provider.Version,
        UpdatedAt = provider.UpdatedAt
    };
}
