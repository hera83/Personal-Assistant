namespace api.Services.OpenAiCompatible.Dtos.Models;

/// <summary>GET /v1/models.</summary>
public class ModelsResponseDto
{
    /// <summary>"list" efter OpenAI-standarden. Bruges af Find automatisk til at skelne en modelliste fra et fejlsvar med status 200.</summary>
    public string? Object { get; set; }

    public List<ModelItemDto> Data { get; set; } = [];

    /// <summary>
    /// Er svaret en modelliste? Nogle servere (fx LM Studio) svarer 200 med {"error": …} på ukendte stier, og det må ikke ligne
    /// en server uden modeller.
    /// </summary>
    public bool IsModelList => Object == "list" || Data.Count > 0;
}
