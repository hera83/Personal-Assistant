namespace api.Services.Ollama.Dtos.Models;

/// <summary>POST /api/generate med keep_alive 0 fjerner modellen fra VRAM.</summary>
public class UnloadRequestDto
{
    public string Model { get; set; } = string.Empty;
    public int KeepAlive { get; set; }
}
