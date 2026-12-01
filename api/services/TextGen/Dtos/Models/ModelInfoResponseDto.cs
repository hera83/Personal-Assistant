namespace api.Services.TextGen.Dtos.Models;

/// <summary>GET /v1/internal/model/info: den indlæste model. model_name er teksten "None", når ingen model er indlæst.</summary>
public class ModelInfoResponseDto
{
    public string? ModelName { get; set; }
    public List<string>? LoraNames { get; set; }
    public string? Loader { get; set; }
}
