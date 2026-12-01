namespace api.Dtos.Projects;

public class ProjectConversationItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public DateTime LastMessageAt { get; set; }
    public int MessageCount { get; set; }
    public Guid? ProjectId { get; set; }
}
