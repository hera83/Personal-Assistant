namespace api.Infrastructure.AiAdapters.Dtos;

/// <summary>En model, der er indlæst på serveren lige nu.</summary>
public class AiLoadedModelDto
{
    public string Name { get; set; } = string.Empty;
    public long? SizeBytes { get; set; }

    /// <summary>Den del, der ligger i VRAM. Mindre end SizeBytes betyder, at resten ligger i RAM.</summary>
    public long? SizeVramBytes { get; set; }

    public int? ContextLength { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
