namespace api.Dtos.Documents;

/// <summary>Vedhæftningen, som er lavet til Markdown (step 54), med ConvertedFrom og Warnings som UploadFile.</summary>
public class AttachDocumentsResponseDto
{
    public FileItemDto File { get; set; } = new();
    public string Path { get; set; } = string.Empty;
    public string? ConvertedFrom { get; set; }
    public List<string> Warnings { get; set; } = [];
}
