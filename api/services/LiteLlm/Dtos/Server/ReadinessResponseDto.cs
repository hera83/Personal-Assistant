namespace api.Services.LiteLlm.Dtos.Server;

/// <summary>
/// GET /health/readiness/details (kræver nøgle, fra v1.84) eller GET /health/readiness (åben). Før v1.84 havde readiness selv versionen.
/// db er "connected", "disconnected" eller "Not connected" uden database.
/// </summary>
public class ReadinessResponseDto
{
    public string? Status { get; set; }
    public string? Db { get; set; }
    public string? LitellmVersion { get; set; }
}
