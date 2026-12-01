namespace api.Repositories.Projects.Dtos;

public class ProjectNoteDto
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
