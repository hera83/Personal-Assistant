namespace api.Services.LlamaSwap.Dtos.Server;

/// <summary>GET /api/version: git-tagget (fx v275), commit og byggedato.</summary>
public class VersionResponseDto
{
    public string? Version { get; set; }
    public string? Commit { get; set; }
    public string? BuildDate { get; set; }
}
