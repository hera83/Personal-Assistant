using api.Infrastructure.Connections;
using api.Managers.Connections.Dtos;
using api.Repositories.McpServers.Dtos;
using api.Tools.Mcp;

namespace api.Dtos.McpServers;

public static class McpServersMapper
{
    public static T ToItemDto<T>(this McpServerDto server) where T : McpServerItemDto, new() => new()
    {
        Id = server.Id,
        Name = server.Name,
        BaseUrl = server.BaseUrl,
        HasApiKey = server.HasApiKey,
        RequestTimeoutSeconds = server.RequestTimeoutSeconds,
        IsActive = server.IsActive,
        LastStatus = server.LastStatus.ToString(),
        LastStatusMessage = server.LastStatusMessage,
        LastCheckedAt = server.LastCheckedAt,
        ServerName = server.ServerName,
        Version = server.Version,
        ToolCount = server.ToolCount,
        EnabledToolCount = server.EnabledToolCount,
        CreatedAt = server.CreatedAt,
        UpdatedAt = server.UpdatedAt
    };

    /// <summary>Adressen er allerede godkendt og gjort ensartet med ConnectionAddress.</summary>
    public static CreateMcpServerDto ToCreateMcpServerDto(this CreateMcpServersRequestDto request, string normalizedBaseUrl) => new()
    {
        Name = request.Name.Trim(),
        BaseUrl = normalizedBaseUrl,
        ApiKey = string.IsNullOrWhiteSpace(request.ApiKey) ? null : request.ApiKey.Trim(),
        RequestTimeoutSeconds = request.RequestTimeoutSeconds,
        IsActive = request.IsActive
    };

    public static UpdateMcpServerDto ToUpdateMcpServerDto(this UpdateMcpServersRequestDto request, string normalizedBaseUrl) => new()
    {
        Name = request.Name.Trim(),
        BaseUrl = normalizedBaseUrl,
        ApiKeyChange = Enum.Parse<SecretChange>(request.ApiKeyChange),
        NewApiKey = request.NewApiKey,
        RequestTimeoutSeconds = request.RequestTimeoutSeconds,
        IsActive = request.IsActive
    };

    public static TestMcpServersResponseDto ToTestMcpServersResponseDto(this ConnectionTestResultDto result) => new()
    {
        Ok = result.Ok,
        Message = result.Message,
        Version = result.Version,
        CheckedAt = result.CheckedAt
    };

    public static List<McpToolItemDto> ToMcpToolItemDtos(this List<McpServerToolDto> tools) => tools.Select(x => new McpToolItemDto
    {
        Id = x.Id,
        Name = x.Name,
        Title = x.Title,
        Description = x.Description,
        InputSchemaJson = x.InputSchemaJson,
        ReadOnlyHint = x.ReadOnlyHint,
        IsEnabled = x.IsEnabled,
        IsReadOnly = x.IsReadOnly,
        IsAvailable = x.IsAvailable,
        ChangedByServer = x.ChangedByServer,
        ToolName = McpTool.NameFor(x.Id)
    }).ToList();

    public static List<UpdateMcpToolDto> ToUpdateMcpToolDtos(this UpdateToolsMcpServersRequestDto request) =>
        request.Tools.Select(x => new UpdateMcpToolDto { ToolId = x.Id, IsEnabled = x.IsEnabled, IsReadOnly = x.IsReadOnly }).ToList();
}
