namespace web.Services.AssistantApi.Dtos.Documents;

/// <summary>Det, der kan uploades og laves til Markdown (step 54): endelserne med punktum, den største fil og en kort oversigt på dansk.</summary>
public class DocumentUploadTypesDto
{
    public List<string> Extensions { get; set; } = [];
    public long MaxUploadBytes { get; set; }
    public string Description { get; set; } = string.Empty;
}
