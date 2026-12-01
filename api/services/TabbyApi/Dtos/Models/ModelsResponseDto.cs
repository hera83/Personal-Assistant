namespace api.Services.TabbyApi.Dtos.Models;

/// <summary>GET /v1/models: med admin-nøglen alle modeller i model_dir, med en API-nøgle kun den indlæste.</summary>
public class ModelsResponseDto
{
    public List<ModelItemDto> Data { get; set; } = [];
}
