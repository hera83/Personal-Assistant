namespace api.Dtos.ModelRoles;

/// <summary>Antallet af tekster af én type med en embedding fra rollens model og i alt.</summary>
public class EmbeddingTypeDto
{
    public string Type { get; set; } = string.Empty;
    public int Done { get; set; }
    public int Total { get; set; }
}
