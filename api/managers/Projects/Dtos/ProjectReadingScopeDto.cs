using api.Repositories.Projects.Dtos;

namespace api.Managers.Projects.Dtos;

/// <summary>
/// Samtalens projekt til oplæsningen (step 69, IProjectManager.ReadingScopeAsync): projektet, projektets mappe med undermapper (hvor et navn findes
/// først) og projektbeskrivelsen (det, der læses op uden sti), eller null, når projektets mappe er slettet.
/// </summary>
public class ProjectReadingScopeDto
{
    public ProjectDto Project { get; set; } = new();
    public List<Guid> FolderIds { get; set; } = [];
    public ProjectBriefFileDto? Brief { get; set; }
}
