namespace api.Services.Xinference.Dtos.Models;

/// <summary>GET /v1/models/{uid}/runtime (fra v4.2.0): det kontekstvindue, modellen er startet med.</summary>
public class RuntimeResponseDto
{
    public int? RuntimeContextLength { get; set; }
}
