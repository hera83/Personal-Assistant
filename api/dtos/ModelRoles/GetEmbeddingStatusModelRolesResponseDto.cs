namespace api.Dtos.ModelRoles;

/// <summary>Embeddings til søgning (step 25): rollen Embeddings' model, om den kan bruges, og hvor mange tekster der har en embedding fra den.</summary>
public class GetEmbeddingStatusModelRolesResponseDto
{
    /// <summary>Rollen Embeddings har en model. Ellers søges der kun på ord (FTS5).</summary>
    public bool HasRole { get; set; }

    public string? ModelName { get; set; }

    /// <summary>Serveren er aktiv, ikke meldt nede og kan lave embeddings.</summary>
    public bool Available { get; set; }

    public int Done { get; set; }
    public int Total { get; set; }

    /// <summary>Pr. type: Memory, Conversations, Documents og Mails.</summary>
    public List<EmbeddingTypeDto> Types { get; set; } = [];
}
