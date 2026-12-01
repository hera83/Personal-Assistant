using api.Data.Models;

namespace api.Repositories.DocumentFiles.Dtos;

/// <summary>En færdig optagelse, der skal have sin række i mødets mappe.</summary>
public class CompleteDocumentRecordingDto
{
    public Guid FolderId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string RelativePath { get; set; } = string.Empty;
    public DocumentSource Source { get; set; } = DocumentSource.Meeting;
}
