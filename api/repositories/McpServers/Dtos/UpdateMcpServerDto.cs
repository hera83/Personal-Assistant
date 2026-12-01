using api.Infrastructure.Connections;

namespace api.Repositories.McpServers.Dtos;

public class UpdateMcpServerDto
{
    public string Name { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Behold, erstat (med NewApiKey) eller ryd tokenet (connections.md regel 3).</summary>
    public SecretChange ApiKeyChange { get; set; } = SecretChange.Keep;

    public string? NewApiKey { get; set; }
    public int RequestTimeoutSeconds { get; set; } = 30;
    public bool IsActive { get; set; } = true;
}
