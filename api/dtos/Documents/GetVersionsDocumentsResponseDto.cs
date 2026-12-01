namespace api.Dtos.Documents;

/// <summary>En fil og dens tidligere versioner, nyeste først.</summary>
public class GetVersionsDocumentsResponseDto
{
    public FileItemDto File { get; set; } = new();
    public string Path { get; set; } = string.Empty;
    public List<VersionItemDto> Versions { get; set; } = [];
}
