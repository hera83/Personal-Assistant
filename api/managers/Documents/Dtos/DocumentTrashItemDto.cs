namespace api.Managers.Documents.Dtos;

/// <summary>En mappe eller fil i papirkurven. Path er mappen, den lå i.</summary>
public class DocumentTrashItemDto
{
    public Guid Id { get; set; }
    public bool IsFolder { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public long? SizeBytes { get; set; }
    public DateTime DeletedAt { get; set; }

    /// <summary>Hvornår den slettes for altid, eller null, når papirkurven aldrig tømmes automatisk.</summary>
    public DateTime? ExpiresAt { get; set; }
}
