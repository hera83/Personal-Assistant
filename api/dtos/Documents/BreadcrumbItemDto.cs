namespace api.Dtos.Documents;

/// <summary>En mappe i stien fra roden.</summary>
public class BreadcrumbItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
