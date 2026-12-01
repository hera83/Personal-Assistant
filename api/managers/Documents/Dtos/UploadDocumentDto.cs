namespace api.Managers.Documents.Dtos;

/// <summary>En fil, der uploades. Content skal kunne søges i (IFormFile.OpenReadStream()), så typen kan tjekkes først.</summary>
public class UploadDocumentDto
{
    public Stream Content { get; set; } = Stream.Null;
    public string FileName { get; set; } = string.Empty;
    public long Length { get; set; }
}
