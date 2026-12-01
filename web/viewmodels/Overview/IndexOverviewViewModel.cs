namespace web.ViewModels.Overview;

/// <summary>Siden Overblik: åbne opgaver med frist først, de aktive projekter og de nyeste møder og samtaler.</summary>
public class IndexOverviewViewModel
{
    public List<OverviewTaskViewModel> Tasks { get; set; } = [];
    public List<OverviewProjectViewModel> Projects { get; set; } = [];
    public List<OverviewMeetingViewModel> Meetings { get; set; } = [];
    public List<OverviewConversationViewModel> Conversations { get; set; } = [];
    public string? Message { get; set; }
    public string? Error { get; set; }
}
