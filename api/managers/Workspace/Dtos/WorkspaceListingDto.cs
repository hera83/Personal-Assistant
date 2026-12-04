using api.Repositories.WorkFiles.Dtos;

namespace api.Managers.Workspace.Dtos;

/// <summary>Filerne i arbejdsmappen og hvor meget der er brugt af grænserne.</summary>
public class WorkspaceListingDto
{
    public List<WorkFileDto> Files { get; set; } = [];
    public long TotalBytes { get; set; }
}
