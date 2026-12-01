using api.Data.Models;

namespace api.Repositories.Projects.Dtos;

/// <summary>Et nyt projekt. Manageren har tjekket navnet, beskrivelsen og tags og oprettet mappen.</summary>
public class CreateProjectDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ProjectStatus Status { get; set; } = ProjectStatus.Active;
    public List<string> Tags { get; set; } = [];
    public Guid? FolderId { get; set; }
}
