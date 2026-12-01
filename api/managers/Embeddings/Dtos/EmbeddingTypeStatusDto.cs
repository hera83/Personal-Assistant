namespace api.Managers.Embeddings.Dtos;

/// <summary>Antallet af tekster af én type (EmbeddingTypes) med en embedding fra rollens model og i alt.</summary>
public class EmbeddingTypeStatusDto
{
    public string Type { get; set; } = string.Empty;
    public int Done { get; set; }
    public int Total { get; set; }
}
