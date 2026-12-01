namespace api.Services.Sglang.Dtos.Models;

/// <summary>GET /v1/models: basismodellen og evt. LoRA-adaptere (--enable-lora).</summary>
public class ModelsResponseDto
{
    public List<ModelItemDto> Data { get; set; } = [];
}
