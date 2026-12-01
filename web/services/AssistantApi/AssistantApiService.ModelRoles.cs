using web.Services.AssistantApi.Dtos.AiServers;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.ModelRoles;

namespace web.Services.AssistantApi;

/// <summary>GPU-profiler og modelroller (api's AiServersController og ModelRolesController). Kræver en indlogget administrator.</summary>
public partial class AssistantApiService
{
    public Task<ApiResult<GpuProfileDto>> GetGpuProfileAsync(Guid serverId, CancellationToken cancellationToken = default) =>
        SendAsync<GpuProfileDto>(HttpMethod.Get, $"AiServers/GetGpuProfile/{serverId}", null, cancellationToken);

    public Task<ApiResult<GpuProfileDto>> UpdateGpuProfileAsync(Guid serverId, UpdateGpuProfileRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<GpuProfileDto>(HttpMethod.Put, $"AiServers/UpdateGpuProfile/{serverId}", request, cancellationToken);

    public Task<ApiResult<ModelRolesOverviewDto>> GetModelRolesAsync(CancellationToken cancellationToken = default) =>
        SendAsync<ModelRolesOverviewDto>(HttpMethod.Get, "ModelRoles/GetOverview", null, cancellationToken);

    public Task<ApiResult<ModelRolesOverviewDto>> SaveModelRolesAsync(SaveModelRolesRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<ModelRolesOverviewDto>(HttpMethod.Put, "ModelRoles/Save", request, cancellationToken);

    public Task<ApiResult<EmbeddingStatusDto>> GetEmbeddingStatusAsync(CancellationToken cancellationToken = default) =>
        SendAsync<EmbeddingStatusDto>(HttpMethod.Get, "ModelRoles/GetEmbeddingStatus", null, cancellationToken);

    /// <summary>Kold indlæsning af en model tog op til 65 s i step 02, så testen må tage længere tid end andre kald.</summary>
    private static readonly TimeSpan ModelTestTimeout = TimeSpan.FromMinutes(10);

    public Task<ApiResult<List<RoleTestResultDto>>> TestModelRolesAsync(string? role = null, CancellationToken cancellationToken = default) =>
        SendAsync<List<RoleTestResultDto>>(HttpMethod.Post, role is null ? "ModelRoles/Test" : $"ModelRoles/Test?role={Uri.EscapeDataString(role)}", null,
            cancellationToken, ModelTestTimeout);
}
