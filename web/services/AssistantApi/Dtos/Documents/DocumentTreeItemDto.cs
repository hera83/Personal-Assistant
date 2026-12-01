namespace web.Services.AssistantApi.Dtos.Documents;

/// <summary>En mappe i mappetræet. Root er Hotel, Meetings eller Projects.</summary>
public class DocumentTreeItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Root { get; set; } = string.Empty;
    public bool IsRoot { get; set; }
    public List<DocumentTreeItemDto> Children { get; set; } = [];
}
