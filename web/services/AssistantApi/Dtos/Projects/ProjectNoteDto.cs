namespace web.Services.AssistantApi.Dtos.Projects;

public class ProjectNoteDto
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
