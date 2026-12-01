namespace web.Services.AssistantApi.Dtos.Documents;

/// <summary>Et afsnit i en fil, fx en kilde fra et svar.</summary>
public class DocumentChunkDto
{
    public Guid FileId { get; set; }
    public int Ordinal { get; set; }
    public string? Heading { get; set; }
    public string Content { get; set; } = string.Empty;
}
