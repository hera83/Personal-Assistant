namespace web.Services.AssistantApi.Dtos.Documents;

/// <summary>
/// En fil efter en ændring og dens sti. Efter en upload eller en vedhæftning (step 54) også endelsen på originalen, når den er lavet om
/// til Markdown (ConvertedFrom, fx ".docx", null for en .md), og det, der ikke kom med (Warnings).
/// </summary>
public class DocumentFileResultDto
{
    public DocumentFileItemDto File { get; set; } = new();
    public string Path { get; set; } = string.Empty;
    public string? ConvertedFrom { get; set; }
    public List<string> Warnings { get; set; } = [];
}
