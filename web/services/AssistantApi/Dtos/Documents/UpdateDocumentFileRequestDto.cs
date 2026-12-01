namespace web.Services.AssistantApi.Dtos.Documents;

/// <summary>Omdøb eller flyt en fil.</summary>
public class UpdateDocumentFileRequestDto
{
    public Guid FolderId { get; set; }
    public string Name { get; set; } = string.Empty;
}
