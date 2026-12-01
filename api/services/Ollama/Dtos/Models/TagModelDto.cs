namespace api.Services.Ollama.Dtos.Models;

public class TagModelDto
{
    public string Name { get; set; } = string.Empty;
    public long? Size { get; set; }

    /// <summary>"sha256:…". SGLang efterligner /api/tags med "sha256:sglang000…", så Find automatisk kan skelne den fra Ollama.</summary>
    public string? Digest { get; set; }
    public DateTime? ModifiedAt { get; set; }
    public ModelDetailsDto? Details { get; set; }
    public List<string>? Capabilities { get; set; }
}
