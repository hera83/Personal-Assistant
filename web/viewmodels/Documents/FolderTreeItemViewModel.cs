namespace web.ViewModels.Documents;

/// <summary>En mappe i mappetræet til venstre. IsOpen er sat for mapperne over den, der vises.</summary>
public class FolderTreeItemViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsRoot { get; set; }
    public bool IsCurrent { get; set; }
    public bool IsOpen { get; set; }
    public List<FolderTreeItemViewModel> Children { get; set; } = [];
}
