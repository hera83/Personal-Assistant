namespace api.Services.LlamaSwap.Dtos.Models;

/// <summary>GET /v1/models med llama-swap's ekstra felter.</summary>
public class ModelListResponseDto
{
    public List<ModelRecordDto> Data { get; set; } = [];
}
