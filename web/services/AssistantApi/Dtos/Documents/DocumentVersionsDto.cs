namespace web.Services.AssistantApi.Dtos.Documents;

/// <summary>En fil og dens tidligere versioner, nyeste først.</summary>
public class DocumentVersionsDto
{
    public DocumentFileItemDto File { get; set; } = new();
    public string Path { get; set; } = string.Empty;
    public List<DocumentVersionItemDto> Versions { get; set; } = [];
}
