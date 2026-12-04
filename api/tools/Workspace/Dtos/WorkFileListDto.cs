namespace api.Tools.Workspace.Dtos;

/// <summary>Filerne i arbejdsmappen, der er brugt af grænserne, og en påmindelse om, at mappen kun er til assistenten.</summary>
public class WorkFileListDto
{
    public int Count { get; set; }
    public int MaxFiles { get; set; }
    public long TotalBytes { get; set; }
    public List<WorkFileListItemDto> Files { get; set; } = [];
    public string Note { get; set; } = string.Empty;
}
