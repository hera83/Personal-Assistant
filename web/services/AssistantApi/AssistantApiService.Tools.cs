using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Tools;

namespace web.Services.AssistantApi;

/// <summary>Værktøjerne og tilladelserne (api's ToolsController) til siden Funktioner.</summary>
public partial class AssistantApiService
{
    public Task<ApiResult<List<ToolDto>>> GetToolsAsync(CancellationToken cancellationToken = default) =>
        SendAsync<List<ToolDto>>(HttpMethod.Get, "Tools/GetAll", null, cancellationToken);

    public Task<ApiResult<List<ToolDto>>> UpdateToolPermissionsAsync(UpdateToolPermissionsRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<List<ToolDto>>(HttpMethod.Put, "Tools/UpdatePermissions", request, cancellationToken);

    public Task<ApiResult<List<ToolDto>>> UpdateToolPolicyAsync(UpdateToolPolicyRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<List<ToolDto>>(HttpMethod.Put, "Tools/UpdatePolicy", request, cancellationToken);
}
