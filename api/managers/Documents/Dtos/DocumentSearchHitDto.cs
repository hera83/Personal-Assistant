using api.Data.Models;

namespace api.Managers.Documents.Dtos;

/// <summary>Et afsnit, der matcher en søgning, med filens sti og et uddrag.</summary>
public class DocumentSearchHitDto
{
    public Guid FileId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public int Ordinal { get; set; }
    public string? Heading { get; set; }
    public string Excerpt { get; set; } = string.Empty;
    public DocumentSource FileSource { get; set; }
}
