namespace api.Services.LocalAi.Dtos.Models;

/// <summary>GET /v1/models/capabilities: modellerne med evner og kontekstvindue.</summary>
public class CapabilitiesResponseDto
{
    public List<ModelCapabilitiesDto> Data { get; set; } = [];
}
