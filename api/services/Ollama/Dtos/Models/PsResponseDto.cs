namespace api.Services.Ollama.Dtos.Models;

/// <summary>GET /api/ps.</summary>
public class PsResponseDto
{
    public List<PsModelDto> Models { get; set; } = [];
}
