namespace api.Repositories.DocumentFiles.Dtos;

/// <summary>Navnet på en fil og mappen, den ligger i, uden indhold (step 62): til titeltræet og navnesøgningen.</summary>
public class DocumentFileNameDto
{
    public Guid Id { get; set; }
    public Guid FolderId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime ContentUpdatedAt { get; set; }
}
