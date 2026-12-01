using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Memory;

namespace web.Services.AssistantApi;

/// <summary>Hukommelsen (api's MemoryController) til siden Hukommelse og sletningen under Indstillinger → Privatliv og data.</summary>
public partial class AssistantApiService
{
    public Task<ApiResult<MemoryOverviewDto>> GetMemoryAsync(CancellationToken cancellationToken = default) =>
        SendAsync<MemoryOverviewDto>(HttpMethod.Get, "Memory/GetAll", null, cancellationToken);

    public Task<ApiResult<MemoryEntryDto>> CreateMemoryAsync(CreateMemoryRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<MemoryEntryDto>(HttpMethod.Post, "Memory/Create", request, cancellationToken);

    public Task<ApiResult<MemoryEntryDto>> UpdateMemoryAsync(Guid id, UpdateMemoryRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<MemoryEntryDto>(HttpMethod.Put, $"Memory/Update/{id}", request, cancellationToken);

    public Task<ApiResult<MemoryEntryDto>> ApproveMemoryAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<MemoryEntryDto>(HttpMethod.Post, $"Memory/Approve/{id}", null, cancellationToken);

    public async Task<ApiResult> DeleteMemoryAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"Memory/Delete/{id}", null, cancellationToken);

    public Task<ApiResult<DeleteAllMemoryResponseDto>> DeleteAllMemoryAsync(CancellationToken cancellationToken = default) =>
        SendAsync<DeleteAllMemoryResponseDto>(HttpMethod.Delete, "Memory/DeleteAll", null, cancellationToken);
}
