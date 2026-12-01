using api.Repositories.DocumentFiles.Dtos;

namespace api.Managers.Documents.Dtos;

/// <summary>En fil og dens tidligere versioner, nyeste først.</summary>
public class DocumentVersionsDto
{
    public DocumentFileDto File { get; set; } = new();
    public string Path { get; set; } = string.Empty;
    public List<DocumentFileVersionDto> Versions { get; set; } = [];
}
