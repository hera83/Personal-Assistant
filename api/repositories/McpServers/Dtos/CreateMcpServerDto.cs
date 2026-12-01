namespace api.Repositories.McpServers.Dtos;

public class CreateMcpServerDto
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Hele adressen på MCP-endpointet. Allerede godkendt af ConnectionAddress.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Token i klartekst, som repositoriet krypterer. Null uden token.</summary>
    public string? ApiKey { get; set; }

    public int RequestTimeoutSeconds { get; set; } = 30;
    public bool IsActive { get; set; } = true;
}
