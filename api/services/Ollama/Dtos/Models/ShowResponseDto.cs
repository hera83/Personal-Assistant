using System.Text.Json;

namespace api.Services.Ollama.Dtos.Models;

/// <summary>POST /api/show.</summary>
public class ShowResponseDto
{
    public List<string> Capabilities { get; set; } = [];
    public ModelDetailsDto? Details { get; set; }

    /// <summary>Nøgler som "gemma4.context_length". Værdierne har forskellige typer.</summary>
    public Dictionary<string, JsonElement>? ModelInfo { get; set; }
}
