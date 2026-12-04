namespace web.Services.AssistantApi.Dtos.Documents;

/// <summary>En ny Markdown-fil. Navnet skal slutte med .md (step 54).</summary>
public class CreateDocumentFileRequestDto
{
    public Guid FolderId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}
