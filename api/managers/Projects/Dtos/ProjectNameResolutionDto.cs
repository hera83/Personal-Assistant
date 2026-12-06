namespace api.Managers.Projects.Dtos;

/// <summary>Opslaget af et projekt ud fra navnet (step 68): projektet, når det er sikkert, ellers forslagene (tom, når intet ligner).</summary>
public class ProjectNameResolutionDto
{
    public ProjectNameMatchDto? Project { get; set; }
    public List<ProjectNameMatchDto> Suggestions { get; set; } = [];
}
