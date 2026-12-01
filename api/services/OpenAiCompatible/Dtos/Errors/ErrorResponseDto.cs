using System.Text.Json;

namespace api.Services.OpenAiCompatible.Dtos.Errors;

/// <summary>
/// Fejl-body fra OpenAI-kompatible servere. Formatet varierer:
/// {"error": {"message": "…"}} (OpenAI, vLLM, LocalAI), {"error": "…"} (TGI og flere), {"detail": "…"} eller {"detail": {"msg": "…"}} (FastAPI) og {"message": "…"}.
/// Derfor er error og detail JsonElement og læses af OpenAiCompatibleService.ReadErrorMessage.
/// </summary>
public class ErrorResponseDto
{
    public JsonElement? Error { get; set; }
    public JsonElement? Detail { get; set; }
    public string? Message { get; set; }
}
