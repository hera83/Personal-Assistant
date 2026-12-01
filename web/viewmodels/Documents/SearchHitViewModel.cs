namespace web.ViewModels.Documents;

public class SearchHitViewModel
{
    public Guid FileId { get; set; }
    public string Path { get; set; } = string.Empty;
    public string? Heading { get; set; }
    public string Excerpt { get; set; } = string.Empty;
    public int Ordinal { get; set; }
}
