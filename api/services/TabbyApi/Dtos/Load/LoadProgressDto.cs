using System.Text.Json;

namespace api.Services.TabbyApi.Dtos.Load;

/// <summary>
/// Et event i indlæsningens strøm: {"model_type": "model", "module": 1, "modules": 67, "status": "processing"} eller en fejl
/// {"error": {"message": "…"}} med status 200. Strømmen slutter uden [DONE], når modellen er indlæst.
/// </summary>
public class LoadProgressDto
{
    public string? ModelType { get; set; }
    public int? Module { get; set; }
    public int? Modules { get; set; }
    public string? Status { get; set; }
    public JsonElement? Error { get; set; }
}
