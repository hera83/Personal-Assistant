namespace api.Services.Xinference.Dtos.Models;

/// <summary>GET /v1/models: de modeller, der kører (er startet) i Xinference, med Xinference's ekstra felter.</summary>
public class ModelListResponseDto
{
    public List<RunningModelDto> Data { get; set; } = [];
}
