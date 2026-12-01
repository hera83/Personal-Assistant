namespace api.Dtos.Projects;

/// <summary>Overblik: de nyeste samtaler og møder, åbne opgaver med frist først og de aktive projekter, med projekternes navne.</summary>
public class GetOverviewProjectsResponseDto
{
    public List<OverviewConversationItemDto> Conversations { get; set; } = [];
    public List<OverviewMeetingItemDto> Meetings { get; set; } = [];
    public List<ProjectTaskItemDto> Tasks { get; set; } = [];
    public List<ProjectItemDto> Projects { get; set; } = [];
}
