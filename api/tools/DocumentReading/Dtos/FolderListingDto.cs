namespace api.Tools.DocumentReading.Dtos;

/// <summary>Indholdet af en mappe. Uden sti er det de tre rødder og titeltræet med alle mapper og dokumenter (step 62).</summary>
public class FolderListingDto
{
    public string Path { get; set; } = string.Empty;
    public List<string> Folders { get; set; } = [];
    public List<FileEntryDto> Files { get; set; } = [];

    /// <summary>Uden sti: titeltræet, mapperne og dokumenterne under rødderne som en indrykket tekst. Mapper slutter med "/".</summary>
    public string? Tree { get; set; }
}
