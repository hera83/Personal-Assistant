namespace web.Services.AssistantApi.Dtos.Documents;

/// <summary>Nyt indhold. ExpectedVersion afviser gemningen med 409, når filen er ændret imens.</summary>
public class UpdateDocumentContentRequestDto
{
    public string Content { get; set; } = string.Empty;
    public int? ExpectedVersion { get; set; }
}
