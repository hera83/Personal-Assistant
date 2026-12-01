namespace api.Services.Ollama.Dtos.Models;

public class PsModelDto
{
    public string Name { get; set; } = string.Empty;
    public long? Size { get; set; }
    public long? SizeVram { get; set; }
    public int? ContextLength { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
