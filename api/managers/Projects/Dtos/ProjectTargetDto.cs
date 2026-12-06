using api.Repositories.Projects.Dtos;

namespace api.Managers.Projects.Dtos;

/// <summary>
/// Projektet, et værktøj skal arbejde i (step 69, IProjectManager.TargetAsync): projektet, eller fejlen til modellen. MatchedFrom er det, brugeren
/// sagde, når projektet blev fundet ud fra et navn, der ligner (så modellen siger navnet).
/// </summary>
public class ProjectTargetDto
{
    public ProjectDto? Project { get; set; }
    public string? MatchedFrom { get; set; }
    public string? Error { get; set; }
}
