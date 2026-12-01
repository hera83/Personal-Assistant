namespace web.Services.AssistantApi.Dtos.Projects;

/// <summary>Projects/Create og Projects/Update.</summary>
public class SaveProjectRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = ProjectStatuses.Active;
    public List<string> Tags { get; set; } = [];
}
