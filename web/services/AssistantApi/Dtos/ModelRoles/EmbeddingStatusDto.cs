namespace web.Services.AssistantApi.Dtos.ModelRoles;

/// <summary>Status for embeddings til søgning (api's ModelRoles/GetEmbeddingStatus, step 25): rollens model og hvor mange tekster der er beregnet.</summary>
public class EmbeddingStatusDto
{
    public bool HasRole { get; set; }
    public string? ModelName { get; set; }
    public bool Available { get; set; }
    public int Done { get; set; }
    public int Total { get; set; }
    public List<EmbeddingTypeStatusDto> Types { get; set; } = [];
}
