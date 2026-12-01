namespace api.Services.LmStudio.Dtos.Models;

/// <summary>
/// GET /api/v1/models (LM Studio 0.4 og nyere). Ældre versioner svarer 200 med {"error": "Unexpected endpoint or method. …"},
/// og så er Models null.
/// </summary>
public class ModelsResponseDto
{
    public List<ModelItemDto>? Models { get; set; }
}
