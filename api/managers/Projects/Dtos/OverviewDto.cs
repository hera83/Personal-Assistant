using api.Repositories.Conversations.Dtos;
using api.Repositories.Meetings.Dtos;
using api.Repositories.TaskItems.Dtos;

namespace api.Managers.Projects.Dtos;

/// <summary>Siden Overblik (step 18): de nyeste samtaler og møder, åbne opgaver med frist først og de aktive projekter.</summary>
public class OverviewDto
{
    public List<ConversationListItemDto> Conversations { get; set; } = [];
    public List<MeetingListItemDto> Meetings { get; set; } = [];
    public List<TaskItemDto> Tasks { get; set; } = [];
    public List<ProjectSummaryDto> Projects { get; set; } = [];

    /// <summary>Navnene på de projekter, samtalerne, møderne og opgaverne hører til.</summary>
    public Dictionary<Guid, string> ProjectNames { get; set; } = [];

    /// <summary>Titlerne på de møder, opgaverne kommer fra.</summary>
    public Dictionary<Guid, string> MeetingTitles { get; set; } = [];
}
