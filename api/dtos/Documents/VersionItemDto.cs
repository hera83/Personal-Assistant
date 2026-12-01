namespace api.Dtos.Documents;

/// <summary>En tidligere version af en fil.</summary>
public class VersionItemDto
{
    public Guid Id { get; set; }
    public int Version { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string ContentSource { get; set; } = string.Empty;
    public DateTime ContentUpdatedAt { get; set; }
}
