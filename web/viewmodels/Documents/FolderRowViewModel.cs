namespace web.ViewModels.Documents;

/// <summary>En undermappe i listen.</summary>
public class FolderRowViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string UpdatedText { get; set; } = string.Empty;
}
