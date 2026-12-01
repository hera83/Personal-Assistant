using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.WebSearch;

namespace web.Services.AssistantApi;

/// <summary>Søgetjenesten til websøgning (api's WebSearchController) til fanen Indstillinger → Websøgning. Kræver en administrator.</summary>
public partial class AssistantApiService
{
    /// <summary>Test forbindelse laver en testsøgning, der kan tage længere end andre kald.</summary>
    private static readonly TimeSpan WebSearchTestTimeout = TimeSpan.FromSeconds(260);

    public Task<ApiResult<WebSearchDto>> GetWebSearchAsync(CancellationToken cancellationToken = default) =>
        SendAsync<WebSearchDto>(HttpMethod.Get, "WebSearch/Get", null, cancellationToken);

    public Task<ApiResult<SaveWebSearchResponseDto>> SaveWebSearchAsync(SaveWebSearchRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<SaveWebSearchResponseDto>(HttpMethod.Put, "WebSearch/Save", request, cancellationToken);

    public async Task<ApiResult> DeleteWebSearchAsync(CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, "WebSearch/Delete", null, cancellationToken);

    public Task<ApiResult<TestWebSearchResponseDto>> TestWebSearchAsync(CancellationToken cancellationToken = default) =>
        SendAsync<TestWebSearchResponseDto>(HttpMethod.Post, "WebSearch/Test", null, cancellationToken, WebSearchTestTimeout);
}
