namespace web.Services.AssistantApi.Dtos.Projects;

/// <summary>Projects/GetOverview: de nyeste samtaler og møder, åbne opgaver med frist først og de aktive projekter.</summary>
public class OverviewDto
{
    public List<ProjectConversationDto> Conversations { get; set; } = [];
    public List<ProjectMeetingDto> Meetings { get; set; } = [];
    public List<ProjectTaskDto> Tasks { get; set; } = [];
    public List<ProjectDto> Projects { get; set; } = [];
}
