namespace api.Dtos.Documents;

/// <summary>
/// De filtyper, der kan uploades og laves til Markdown (step 54): Extensions med punktum og små bogstaver (til accept på siden), den største
/// upload i bytes og en kort tekst til brugeren.
/// </summary>
public class GetUploadTypesDocumentsResponseDto
{
    public List<string> Extensions { get; set; } = [];
    public long MaxUploadBytes { get; set; }
    public string Description { get; set; } = string.Empty;
}
