namespace api.Services.Vllm.Dtos.Server;

/// <summary>GET /version: {"version": "0.34.0"}. Altid åben, også når serveren har en nøgle.</summary>
public class VersionResponseDto
{
    public string? Version { get; set; }
}
