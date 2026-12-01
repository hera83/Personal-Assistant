namespace api.Tools.DocumentReading.Dtos;

/// <summary>Indholdet af en mappe. Uden sti er det de tre rødder.</summary>
public class FolderListingDto
{
    public string Path { get; set; } = string.Empty;
    public List<string> Folders { get; set; } = [];
    public List<FileEntryDto> Files { get; set; } = [];
}
