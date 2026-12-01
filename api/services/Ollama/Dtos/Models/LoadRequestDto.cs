namespace api.Services.Ollama.Dtos.Models;

/// <summary>POST /api/generate uden prompt indlæser modellen i VRAM (opvarmning).</summary>
public class LoadRequestDto
{
    public string Model { get; set; } = string.Empty;
    public bool Stream { get; set; }
    public string? KeepAlive { get; set; }
    public LoadOptionsDto? Options { get; set; }
}
