namespace web.ViewModels.Documents;

/// <summary>Papirkurven.</summary>
public class TrashDocumentsViewModel
{
    public List<TrashItemViewModel> Items { get; set; } = [];
    public string RetentionText { get; set; } = string.Empty;
    public string? Message { get; set; }
    public string? Error { get; set; }
}
