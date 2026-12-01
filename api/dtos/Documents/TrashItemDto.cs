namespace api.Dtos.Documents;

/// <summary>En mappe eller fil i papirkurven. Path er mappen, den lå i. ExpiresAt er null, når papirkurven aldrig tømmes automatisk.</summary>
public class TrashItemDto
{
    public Guid Id { get; set; }
    public bool IsFolder { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public long? SizeBytes { get; set; }
    public DateTime DeletedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
