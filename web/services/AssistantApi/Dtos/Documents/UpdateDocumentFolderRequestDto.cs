namespace web.Services.AssistantApi.Dtos.Documents;

/// <summary>Omdøb eller flyt en mappe.</summary>
public class UpdateDocumentFolderRequestDto
{
    public Guid ParentId { get; set; }
    public string Name { get; set; } = string.Empty;
}
