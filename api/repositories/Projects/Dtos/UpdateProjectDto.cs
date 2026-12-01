using api.Data.Models;

namespace api.Repositories.Projects.Dtos;

public class UpdateProjectDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ProjectStatus Status { get; set; }
    public List<string> Tags { get; set; } = [];
    public Guid? FolderId { get; set; }
}
