using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.McpServers;

namespace web.Services.AssistantApi;

/// <summary>Eksterne MCP-servere og deres værktøjer (api's McpServersController) til Indstillinger → MCP-servere. Kræver en administrator.</summary>
public partial class AssistantApiService
{
    /// <summary>Test forbindelse henter hele værktøjslisten og kan tage serverens timeout (højst 300 s) plus lidt.</summary>
    private static readonly TimeSpan McpServerTestTimeout = TimeSpan.FromSeconds(320);

    public Task<ApiResult<List<McpServerDto>>> GetMcpServersAsync(CancellationToken cancellationToken = default) =>
        SendAsync<List<McpServerDto>>(HttpMethod.Get, "McpServers/GetAll", null, cancellationToken);

    public Task<ApiResult<McpServerDto>> GetMcpServerAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<McpServerDto>(HttpMethod.Get, $"McpServers/GetById/{id}", null, cancellationToken);

    public Task<ApiResult<McpServerDto>> CreateMcpServerAsync(CreateMcpServerRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<McpServerDto>(HttpMethod.Post, "McpServers/Create", request, cancellationToken);

    public Task<ApiResult<McpServerDto>> UpdateMcpServerAsync(Guid id, UpdateMcpServerRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<McpServerDto>(HttpMethod.Put, $"McpServers/Update/{id}", request, cancellationToken);

    public async Task<ApiResult> DeleteMcpServerAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"McpServers/Delete/{id}", null, cancellationToken);

    public Task<ApiResult<TestMcpServerResponseDto>> TestMcpServerAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<TestMcpServerResponseDto>(HttpMethod.Post, $"McpServers/Test/{id}", null, cancellationToken, McpServerTestTimeout);

    public Task<ApiResult<McpToolsDto>> GetMcpToolsAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<McpToolsDto>(HttpMethod.Get, $"McpServers/GetTools/{id}", null, cancellationToken);

    public Task<ApiResult<McpToolsDto>> UpdateMcpToolsAsync(Guid id, UpdateMcpToolsRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<McpToolsDto>(HttpMethod.Put, $"McpServers/UpdateTools/{id}", request, cancellationToken);
}
