using api.Data.Models;

namespace api.Managers.Documents.Dtos;

/// <summary>En mappe i mappetræet med sine undermapper sorteret efter navn.</summary>
public class DocumentTreeNodeDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DocumentRoot Root { get; set; }
    public bool IsRoot { get; set; }
    public List<DocumentTreeNodeDto> Children { get; set; } = [];
}
