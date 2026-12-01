namespace api.Services.Xinference.Dtos.Server;

/// <summary>GET /v1/cluster/version: kun uden login (auth false) eller for en administrator, der er logget ind. En API-nøgle får 403.</summary>
public class VersionResponseDto
{
    public string? Version { get; set; }
}
