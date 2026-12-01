namespace api.Services.Ollama.Dtos.Models;

/// <summary>En linje i den streamede fremdrift fra /api/pull.</summary>
public class PullProgressDto
{
    public string? Status { get; set; }
    public string? Digest { get; set; }
    public long? Total { get; set; }
    public long? Completed { get; set; }
    public string? Error { get; set; }
}
