namespace api.Dtos.Documents;

/// <summary>En fil. Source er, hvor filen kommer fra (User, Assistant, Upload, Mail eller Web), og ContentSource, hvem der skrev det nuværende indhold.</summary>
public class FileItemDto
{
    public Guid Id { get; set; }
    public Guid FolderId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string Source { get; set; } = string.Empty;
    public string ContentSource { get; set; } = string.Empty;
    public int Version { get; set; }
    public DateTime ContentUpdatedAt { get; set; }

    /// <summary>Pending, Indexed, NotSupported eller Failed.</summary>
    public string IndexState { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
