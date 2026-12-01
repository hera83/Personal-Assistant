namespace api.Managers.Embeddings.Dtos;

/// <summary>Status for embeddings (step 25): rollens model, om den kan bruges, og hvor mange tekster der er beregnet med den.</summary>
public class EmbeddingStatusDto
{
    /// <summary>Rollen Embeddings har en model. Ellers søges der kun med FTS5.</summary>
    public bool HasRole { get; set; }

    public string? ModelName { get; set; }

    /// <summary>Serveren er aktiv, ikke meldt nede og kan lave embeddings.</summary>
    public bool Available { get; set; }

    public int Done { get; set; }
    public int Total { get; set; }
    public List<EmbeddingTypeStatusDto> Types { get; set; } = [];
}
