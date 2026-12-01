namespace api.Dtos.Documents;

/// <summary>En mappe i mappetræet med undermapperne.</summary>
public class TreeItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Root { get; set; } = string.Empty;
    public bool IsRoot { get; set; }
    public List<TreeItemDto> Children { get; set; } = [];
}
