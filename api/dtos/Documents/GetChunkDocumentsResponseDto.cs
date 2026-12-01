namespace api.Dtos.Documents;

/// <summary>Et afsnit i søgeindekset (fx en kilde fra et svar).</summary>
public class GetChunkDocumentsResponseDto
{
    public Guid FileId { get; set; }
    public int Ordinal { get; set; }
    public string? Heading { get; set; }
    public string Content { get; set; } = string.Empty;
}
