using api.Data.Models;
using api.Managers.MeetingReports;
using api.Managers.Projects.Dtos;
using api.Repositories.Conversations.Dtos;
using api.Repositories.Deliverables.Dtos;
using api.Repositories.Meetings.Dtos;
using api.Repositories.Projects.Dtos;
using api.Repositories.TaskItems.Dtos;

namespace api.Dtos.Projects;

public static class ProjectsMapper
{
    public static SaveProjectDto ToSaveProjectDto(this CreateProjectsRequestDto request) =>
        ToSaveProjectDto(request.Name, request.Description, request.Status, request.Tags);

    public static SaveProjectDto ToSaveProjectDto(this UpdateProjectsRequestDto request) =>
        ToSaveProjectDto(request.Name, request.Description, request.Status, request.Tags);

    public static ProjectTaskDto ToProjectTaskDto(this AddTaskProjectsRequestDto request) => new()
    {
        Title = request.Title,
        Assignee = request.Assignee,
        DueDate = request.DueDate
    };

    public static T Fill<T>(this ProjectSummaryDto summary, T dto) where T : ProjectItemDto
    {
        var project = summary.Project;
        dto.Id = project.Id;
        dto.Name = project.Name;
        dto.Description = project.Description;
        dto.Status = project.Status.ToString();
        dto.Tags = project.Tags;
        dto.FolderId = project.FolderId;
        dto.FolderPath = summary.FolderPath;
        dto.BriefFileId = project.BriefFileId;
        dto.ConversationCount = summary.ConversationCount;
        dto.MeetingCount = summary.MeetingCount;
        dto.OpenTaskCount = summary.OpenTaskCount;
        dto.CreatedAt = project.CreatedAt;
        dto.UpdatedAt = project.UpdatedAt;
        return dto;
    }

    public static GetByIdProjectsResponseDto ToGetByIdProjectsResponseDto(this ProjectWorkspaceDto workspace)
    {
        var dto = workspace.Summary.Fill(new GetByIdProjectsResponseDto());
        dto.Notes = [.. workspace.Notes.Select(x => x.Fill(new ProjectNoteItemDto()))];
        dto.Conversations = [.. workspace.Conversations.Select(x => x.Fill(new ProjectConversationItemDto()))];
        dto.Meetings = [.. workspace.Meetings.Select(x => x.Fill(new ProjectMeetingItemDto()))];
        dto.Tasks = [.. workspace.Tasks.Select(x => x.Fill(new ProjectTaskItemDto(), workspace.MeetingTitles, null))];
        dto.Deliverables = [.. workspace.Deliverables.Select(ToItem)];
        dto.BriefFileId = workspace.Brief?.FileId ?? dto.BriefFileId;
        dto.BriefPath = workspace.Brief?.Path;
        return dto;
    }

    public static GetOverviewProjectsResponseDto ToGetOverviewProjectsResponseDto(this OverviewDto overview) => new()
    {
        Conversations = [.. overview.Conversations.Select(x =>
        {
            var item = x.Fill(new OverviewConversationItemDto());
            item.ProjectName = x.ProjectId is { } id ? overview.ProjectNames.GetValueOrDefault(id) : null;
            return item;
        })],
        Meetings = [.. overview.Meetings.Select(x =>
        {
            var item = x.Fill(new OverviewMeetingItemDto());
            item.ProjectName = x.ProjectId is { } id ? overview.ProjectNames.GetValueOrDefault(id) : null;
            return item;
        })],
        Tasks = [.. overview.Tasks.Select(x => x.Fill(new ProjectTaskItemDto(), overview.MeetingTitles, overview.ProjectNames))],
        Projects = [.. overview.Projects.Select(x => x.Fill(new ProjectItemDto()))]
    };

    public static T Fill<T>(this ProjectNoteDto note, T dto) where T : ProjectNoteItemDto
    {
        dto.Id = note.Id;
        dto.Text = note.Text;
        dto.CreatedAt = note.CreatedAt;
        dto.UpdatedAt = note.UpdatedAt;
        return dto;
    }

    public static T Fill<T>(this TaskItemDto task, T dto, IReadOnlyDictionary<Guid, string> meetingTitles, IReadOnlyDictionary<Guid, string>? projectNames)
        where T : ProjectTaskItemDto
    {
        dto.Id = task.Id;
        dto.Title = task.Title;
        dto.Assignee = task.Assignee;
        dto.DueDate = task.DueDate;
        dto.IsDone = task.IsDone;
        dto.Origin = task.Origin.ToString();
        dto.MeetingId = task.MeetingId;
        dto.MeetingTitle = task.MeetingId is { } meeting ? meetingTitles.GetValueOrDefault(meeting) : null;
        dto.ProjectId = task.ProjectId;
        dto.ProjectName = task.ProjectId is { } project && projectNames is not null ? projectNames.GetValueOrDefault(project) : null;
        return dto;
    }

    private static T Fill<T>(this ConversationListItemDto conversation, T dto) where T : ProjectConversationItemDto
    {
        dto.Id = conversation.Id;
        dto.Title = conversation.Title;
        dto.Summary = conversation.Summary;
        dto.LastMessageAt = conversation.LastMessageAt;
        dto.MessageCount = conversation.MessageCount;
        dto.ProjectId = conversation.ProjectId;
        return dto;
    }

    private static T Fill<T>(this MeetingListItemDto meeting, T dto) where T : ProjectMeetingItemDto
    {
        dto.Id = meeting.Id;
        dto.Title = meeting.Title;
        dto.Status = meeting.Status.ToString();
        dto.StartedAt = meeting.StartedAt;
        dto.DurationMs = meeting.DurationMs;
        dto.ParticipantCount = meeting.ParticipantCount;
        dto.ReportStatus = meeting.ReportStatus?.ToString();
        dto.ReportReviewed = meeting.ReportReviewed;
        dto.CreatedAt = meeting.CreatedAt;
        dto.ProjectId = meeting.ProjectId;
        return dto;
    }

    private static ProjectDeliverableItemDto ToItem(DeliverableDto deliverable) => new()
    {
        Id = deliverable.Id,
        Kind = deliverable.Kind.ToString(),
        KindName = DeliverablePrompts.KindName(deliverable.Kind),
        Status = deliverable.Status.ToString(),
        FileName = deliverable.FileName,
        FileId = deliverable.FileId,
        FileInTrash = deliverable.FileInTrash,
        FileSizeBytes = deliverable.FileSizeBytes,
        MeetingId = deliverable.MeetingId,
        MeetingTitle = deliverable.MeetingTitle,
        ConversationId = deliverable.ConversationId,
        ConversationTitle = deliverable.ConversationTitle,
        Error = deliverable.Error,
        CreatedAt = deliverable.CreatedAt
    };

    private static SaveProjectDto ToSaveProjectDto(string name, string? description, string? status, List<string>? tags) => new()
    {
        Name = name,
        Description = description,
        Status = status is null ? ProjectStatus.Active : Enum.Parse<ProjectStatus>(status),
        Tags = tags ?? []
    };
}
