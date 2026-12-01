namespace web.ViewModels.Documents;

public class TrashItemViewModel
{
    public Guid Id { get; set; }
    public bool IsFolder { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string DeletedText { get; set; } = string.Empty;
    public string? ExpiresText { get; set; }
    public string? SizeText { get; set; }
}
