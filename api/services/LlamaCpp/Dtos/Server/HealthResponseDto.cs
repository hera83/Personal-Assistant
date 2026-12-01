namespace api.Services.LlamaCpp.Dtos.Server;

/// <summary>GET /health: {"status": "ok"}. Åben uden nøgle. Svarer 503 "Loading model", mens modellen indlæses.</summary>
public class HealthResponseDto
{
    public string? Status { get; set; }
}
