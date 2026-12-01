namespace api.Tools.DocumentReading.Dtos;

/// <summary>Et afsnit, der matcher søgningen.</summary>
public class SearchHitDto
{
    public string Path { get; set; } = string.Empty;
    public string? Heading { get; set; }
    public string Excerpt { get; set; } = string.Empty;
}
