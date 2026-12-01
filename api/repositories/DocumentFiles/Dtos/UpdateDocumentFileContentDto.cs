using api.Data.Models;

namespace api.Repositories.DocumentFiles.Dtos;

/// <summary>Nyt indhold til en fil. Det nuværende indhold gemmes som en version.</summary>
public class UpdateDocumentFileContentDto
{
    public string ContentType { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public DocumentSource ContentSource { get; set; }
    public Stream Content { get; set; } = Stream.Null;
}
