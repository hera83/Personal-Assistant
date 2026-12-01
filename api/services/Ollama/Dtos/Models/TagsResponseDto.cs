namespace api.Services.Ollama.Dtos.Models;

/// <summary>GET /api/tags.</summary>
public class TagsResponseDto
{
    public List<TagModelDto> Models { get; set; } = [];
}
