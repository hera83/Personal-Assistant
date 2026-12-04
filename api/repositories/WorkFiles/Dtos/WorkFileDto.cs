namespace api.Repositories.WorkFiles.Dtos;

/// <summary>En fil i arbejdsmappen (metadata). UpdatedAt er, hvornår filen sidst blev rettet.</summary>
public class WorkFileDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
