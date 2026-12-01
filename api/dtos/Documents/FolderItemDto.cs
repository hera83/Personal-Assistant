namespace api.Dtos.Documents;

/// <summary>En mappe. Root er Hotel, Meetings eller Projects.</summary>
public class FolderItemDto
{
    public Guid Id { get; set; }
    public Guid? ParentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Root { get; set; } = string.Empty;
    public bool IsRoot { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
