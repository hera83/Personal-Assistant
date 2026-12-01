namespace api.Services.KoboldCpp.Dtos.Server;

/// <summary>GET /api/extra/version (altid åben): {"result": "KoboldCpp", "version": "1.125.1", …}.</summary>
public class VersionResponseDto
{
    public string? Result { get; set; }
    public string? Version { get; set; }
}
