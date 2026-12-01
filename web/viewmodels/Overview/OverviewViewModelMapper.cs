using web.Extensions;
using web.Services.AssistantApi.Dtos.Meetings;
using web.Services.AssistantApi.Dtos.Projects;
using web.ViewModels.Meetings;
using web.ViewModels.Projects;

namespace web.ViewModels.Overview;

/// <summary>Overblik (step 18) ud fra Projects/GetOverview.</summary>
public static class OverviewViewModelMapper
{
    public static IndexOverviewViewModel ToIndexOverviewViewModel(this OverviewDto overview, DateOnly today, string? message, string? error) => new()
    {
        Tasks = overview.Tasks.Select(x => ToOverviewTaskViewModel(x, today)).ToList(),
        Projects = overview.Projects.Select(x => new OverviewProjectViewModel
        {
            Id = x.Id,
            Name = x.Name,
            CountsText = ProjectsViewModelMapper.CountsText(x.ConversationCount, x.MeetingCount, x.OpenTaskCount)
        }).ToList(),
        Meetings = overview.Meetings.Select(ToOverviewMeetingViewModel).ToList(),
        Conversations = overview.Conversations.Select(x => new OverviewConversationViewModel
        {
            Id = x.Id,
            Title = x.Title,
            MetaText = Join(x.LastMessageAt.ToLocalDisplay(), x.MessageCount == 1 ? "1 besked" : $"{x.MessageCount} beskeder", x.ProjectName)
        }).ToList(),
        Message = message,
        Error = error
    };

    private static OverviewTaskViewModel ToOverviewTaskViewModel(ProjectTaskDto task, DateOnly today) => new()
    {
        Id = task.Id,
        Title = task.Title,
        Assignee = task.Assignee,
        Initials = task.Assignee is null ? null : MeetingsViewModelMapper.Initials(task.Assignee),
        DueText = ProjectsViewModelMapper.DueText(task.DueDate),
        DueKind = ProjectsViewModelMapper.DueKind(task.DueDate, task.IsDone, today),
        ProjectId = task.ProjectId,
        ProjectName = task.ProjectName,
        MeetingId = task.MeetingId,
        MeetingTitle = task.MeetingTitle
    };

    private static OverviewMeetingViewModel ToOverviewMeetingViewModel(ProjectMeetingDto meeting)
    {
        var (kind, label) = MeetingsViewModelMapper.Status(meeting.Status);
        return new OverviewMeetingViewModel
        {
            Id = meeting.Id,
            Title = meeting.Title,
            StatusKind = kind,
            StatusLabel = label,
            IsStopped = meeting.Status == MeetingStatuses.Stopped,
            MetaText = Join(meeting.StartedAt?.ToLocalDisplay() ?? "Oprettet " + meeting.CreatedAt.ToLocalDisplay(), meeting.ProjectName)
        };
    }

    private static string Join(params string?[] parts) => string.Join(" · ", parts.Where(x => !string.IsNullOrEmpty(x)));
}
