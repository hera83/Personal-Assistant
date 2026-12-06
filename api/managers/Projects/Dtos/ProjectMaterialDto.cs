using api.Repositories.Projects.Dtos;
using api.Repositories.TaskItems.Dtos;

namespace api.Managers.Projects.Dtos;

/// <summary>
/// Det, assistenten arbejder ud fra i et projekt (step 68): projektet, mappen, projektbeskrivelsen med teksten, de åbne opgaver, noterne (nyeste
/// først) og filerne i projektets mappe med undermapper (nyeste først).
/// </summary>
public class ProjectMaterialDto
{
    public ProjectDto Project { get; set; } = new();
    public string? FolderPath { get; set; }

    /// <summary>Projektets mappe med undermapper, eller tom, når mappen er slettet.</summary>
    public List<Guid> FolderIds { get; set; } = [];

    public ProjectBriefFileDto? Brief { get; set; }

    /// <summary>Teksten i projektbeskrivelsen, eller null, når den ikke findes eller ikke kan læses.</summary>
    public string? BriefText { get; set; }

    public List<TaskItemDto> OpenTasks { get; set; } = [];
    public List<ProjectNoteDto> Notes { get; set; } = [];
    public List<ProjectFileDto> Files { get; set; } = [];
}
