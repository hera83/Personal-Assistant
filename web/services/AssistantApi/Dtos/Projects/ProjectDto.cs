namespace web.Services.AssistantApi.Dtos.Projects;

/// <summary>Et projekt fra Projects/GetAll, Create og Update (step 18). Status er Active, OnHold eller Completed.</summary>
public class ProjectDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = [];
    public Guid? FolderId { get; set; }
    public string? FolderPath { get; set; }
    public int ConversationCount { get; set; }
    public int MeetingCount { get; set; }
    public int OpenTaskCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
