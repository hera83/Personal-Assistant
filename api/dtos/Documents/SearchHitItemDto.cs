namespace api.Dtos.Documents;

/// <summary>Et afsnit, der matcher søgningen.</summary>
public class SearchHitItemDto
{
    public Guid FileId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public int Ordinal { get; set; }
    public string? Heading { get; set; }
    public string Excerpt { get; set; } = string.Empty;
}
