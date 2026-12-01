namespace api.Managers.Documents.Dtos;

/// <summary>En mappe i stien fra roden ned til den mappe, der vises.</summary>
public class DocumentBreadcrumbDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
