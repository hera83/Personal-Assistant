namespace api.Tools.ProjectSearching.Dtos;

public class ProjectSearchResultDto
{
    public List<ProjectHitDto> Projects { get; set; } = [];

    /// <summary>Projektet, samtalen eller mødet hører til, eller null.</summary>
    public string? CurrentProject { get; set; }
}
