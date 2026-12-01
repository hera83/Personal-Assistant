namespace web.Services.AssistantApi.Dtos.Documents;

/// <summary>En fil efter en ændring og dens sti.</summary>
public class DocumentFileResultDto
{
    public DocumentFileItemDto File { get; set; } = new();
    public string Path { get; set; } = string.Empty;
}
