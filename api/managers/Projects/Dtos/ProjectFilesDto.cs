namespace api.Managers.Projects.Dtos;

/// <summary>
/// Filerne i projektets mappe med undermapper (step 69, ProjectMaterial.FilesAsync): mapperne, mappens sti, filerne (de nyeste først, højst det, der
/// blev bedt om) og hvor mange der er i alt. Tom, når projektets mappe er slettet.
/// </summary>
public class ProjectFilesDto
{
    public List<Guid> FolderIds { get; set; } = [];
    public string? FolderPath { get; set; }
    public List<ProjectFileDto> Files { get; set; } = [];
    public int Total { get; set; }
}
