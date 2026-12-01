namespace api.Data.Models;

/// <summary>Et tidligere indhold af en fil (de seneste 20 pr. fil). Ejes af filen og dens repository (repositories.md regel 4).</summary>
public class DocumentFileVersion : EntityBase
{
    public Guid UserId { get; set; }
    public Guid DocumentFileId { get; set; }
    public DocumentFile? DocumentFile { get; set; }
    public int Version { get; set; }
    public string RelativePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    /// <summary>Hvem der skrev dette indhold.</summary>
    public DocumentSource ContentSource { get; set; }

    /// <summary>Hvornår dette indhold blev gemt.</summary>
    public DateTime ContentUpdatedAt { get; set; }
}
