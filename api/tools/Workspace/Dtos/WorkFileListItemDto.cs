namespace api.Tools.Workspace.Dtos;

/// <summary>En fil i arbejdsmappen. UpdatedAt er, hvornår den sidst blev gemt, i dansk tid (YYYY-MM-DDTHH:mm).</summary>
public class WorkFileListItemDto
{
    public string Name { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string UpdatedAt { get; set; } = string.Empty;
}
