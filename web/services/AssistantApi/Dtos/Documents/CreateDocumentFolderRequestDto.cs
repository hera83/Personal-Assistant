namespace web.Services.AssistantApi.Dtos.Documents;

public class CreateDocumentFolderRequestDto
{
    public Guid ParentId { get; set; }
    public string Name { get; set; } = string.Empty;
}
