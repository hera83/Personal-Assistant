using api.Repositories.Projects.Dtos;

namespace api.Managers.Projects.Dtos;

public class ProjectNoteResultDto
{
    public ProjectOutcome Outcome { get; set; }
    public ProjectNoteDto? Note { get; set; }
    public string? Error { get; set; }
}
