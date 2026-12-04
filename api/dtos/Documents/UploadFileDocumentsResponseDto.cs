namespace api.Dtos.Documents;

/// <summary>
/// Den uploadede fil, som er lavet til Markdown (step 54). ConvertedFrom er originalens endelse (fx ".docx"), null for en .md og tom for en
/// fil uden endelse. Warnings er det, der ikke kom med i Markdown (fx billeder).
/// </summary>
public class UploadFileDocumentsResponseDto
{
    public FileItemDto File { get; set; } = new();
    public string Path { get; set; } = string.Empty;
    public string? ConvertedFrom { get; set; }
    public List<string> Warnings { get; set; } = [];
}
