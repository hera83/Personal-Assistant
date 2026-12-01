using System.Text;
using System.Text.Json;
using web.Services.AssistantApi.Dtos.AiServers;
using web.Services.AssistantApi.Dtos.Common;

namespace web.Services.AssistantApi;

/// <summary>AI-servere og deres modeller (api's AiServersController). Kræver en indlogget administrator.</summary>
public partial class AssistantApiService
{
    public Task<ApiResult<List<AiServerTypeDto>>> GetAiServerTypesAsync(CancellationToken cancellationToken = default) =>
        SendAsync<List<AiServerTypeDto>>(HttpMethod.Get, "AiServers/GetTypes", null, cancellationToken);

    public Task<ApiResult<List<AiServerDto>>> GetAiServersAsync(CancellationToken cancellationToken = default) =>
        SendAsync<List<AiServerDto>>(HttpMethod.Get, "AiServers/GetAll", null, cancellationToken);

    public Task<ApiResult<AiServerDto>> GetAiServerAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<AiServerDto>(HttpMethod.Get, $"AiServers/GetById/{id}", null, cancellationToken);

    public Task<ApiResult<DetectAiServerResponseDto>> DetectAiServerAsync(DetectAiServerRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<DetectAiServerResponseDto>(HttpMethod.Post, "AiServers/Detect", request, cancellationToken);

    public Task<ApiResult<AiServerDto>> CreateAiServerAsync(CreateAiServerRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<AiServerDto>(HttpMethod.Post, "AiServers/Create", request, cancellationToken);

    public Task<ApiResult<AiServerDto>> UpdateAiServerAsync(Guid id, UpdateAiServerRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<AiServerDto>(HttpMethod.Put, $"AiServers/Update/{id}", request, cancellationToken);

    public async Task<ApiResult> DeleteAiServerAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"AiServers/Delete/{id}", null, cancellationToken);

    public Task<ApiResult<TestAiServerResponseDto>> TestAiServerAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<TestAiServerResponseDto>(HttpMethod.Post, $"AiServers/Test/{id}", null, cancellationToken);

    public Task<ApiResult<ModelOverviewResponseDto>> GetAiServerModelsAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<ModelOverviewResponseDto>(HttpMethod.Get, $"AiServers/GetModels/{id}", null, cancellationToken);

    public Task<ApiResult<List<EnabledModelDto>>> GetEnabledModelsAsync(Guid serverId, CancellationToken cancellationToken = default) =>
        SendAsync<List<EnabledModelDto>>(HttpMethod.Get, $"AiServers/GetEnabledModels/{serverId}", null, cancellationToken);

    public Task<ApiResult<EnabledModelDto>> GetEnabledModelAsync(Guid modelId, CancellationToken cancellationToken = default) =>
        SendAsync<EnabledModelDto>(HttpMethod.Get, $"AiServers/GetEnabledModel/{modelId}", null, cancellationToken);

    public Task<ApiResult<EnabledModelDto>> EnableModelAsync(Guid serverId, EnableModelRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<EnabledModelDto>(HttpMethod.Post, $"AiServers/EnableModel/{serverId}", request, cancellationToken);

    public Task<ApiResult<EnabledModelDto>> UpdateEnabledModelAsync(Guid modelId, UpdateEnabledModelRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<EnabledModelDto>(HttpMethod.Put, $"AiServers/UpdateEnabledModel/{modelId}", request, cancellationToken);

    public async Task<ApiResult> DisableModelAsync(Guid modelId, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"AiServers/DisableModel/{modelId}", null, cancellationToken);

    public async Task<ApiResult> UnloadModelAsync(Guid serverId, UnloadModelRequestDto request, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Post, $"AiServers/UnloadModel/{serverId}", request, cancellationToken);

    public Task<ApiResult<ModelOperationDto>> StartModelOperationAsync(Guid serverId, StartOperationRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<ModelOperationDto>(HttpMethod.Post, $"AiServers/StartOperation/{serverId}", request, cancellationToken);

    public Task<ApiResult<List<ModelOperationDto>>> GetModelOperationsAsync(Guid serverId, CancellationToken cancellationToken = default) =>
        SendAsync<List<ModelOperationDto>>(HttpMethod.Get, $"AiServers/GetOperations/{serverId}", null, cancellationToken);

    public async Task<ApiResult> CancelModelOperationAsync(Guid operationId, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Post, $"AiServers/CancelOperation/{operationId}", null, cancellationToken);

    private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string endpoint, object? body, CancellationToken cancellationToken, TimeSpan? timeout = null)
    {
        using var client = await CreateClientAsync(cancellationToken);
        if (timeout is not null)
        {
            client.Timeout = timeout.Value;
        }

        using var message = new HttpRequestMessage(method, endpoint)
        {
            Content = body is null ? null : new StringContent(JsonSerializer.Serialize(body, body.GetType(), JsonOptions), Encoding.UTF8, "application/json")
        };
        using var response = await SendAsync(client, message, cancellationToken);
        return await ToResultAsync<T>(response, cancellationToken);
    }
}
