using System.Text.Json;

namespace api.Services.OpenAiCompatible.Dtos.Chat;

/// <summary>Et stykke i det streamede svar (server-sent events: "data: {...}").</summary>
public class ChatCompletionChunkDto
{
    public List<ChunkChoiceDto> Choices { get; set; } = [];
    public UsageDto? Usage { get; set; }

    /// <summary>Udvidelse i llama.cpp: tiderne for svaret, i det sidste stykke.</summary>
    public TimingsDto? Timings { get; set; }

    /// <summary>
    /// En fejl midt i strømmen, efter at HTTP-status 200 er sendt, fx TGI's {"error": {"message": "…", "http_status_code": 422}}
    /// eller vLLM's {"error": {"message": "…", "code": 400}}. Formatet er som i ErrorResponseDto.
    /// </summary>
    public JsonElement? Error { get; set; }
}
