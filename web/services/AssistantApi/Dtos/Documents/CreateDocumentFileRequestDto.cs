namespace web.Services.AssistantApi.Dtos.Documents;

/// <summary>En ny tekstfil (.md, .txt eller .csv).</summary>
public class CreateDocumentFileRequestDto
{
    public Guid FolderId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}
