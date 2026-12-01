namespace api.Services.Vllm.Dtos.Models;

/// <summary>GET /v1/models: basismodellen (ét kort pr. --served-model-name) og evt. LoRA-adaptere.</summary>
public class ModelsResponseDto
{
    public List<ModelItemDto> Data { get; set; } = [];
}
