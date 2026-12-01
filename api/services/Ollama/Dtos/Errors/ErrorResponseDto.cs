namespace api.Services.Ollama.Dtos.Errors;

/// <summary>Ollamas fejl-body: {"error": "..."}.</summary>
public class ErrorResponseDto
{
    public string? Error { get; set; }
}
