namespace web.Services.AssistantApi.Dtos.Projects;

/// <summary>Projektet med noter, samtaler, møder, opgaver og leverancer (Projects/GetById). Filerne hentes med Documents/GetFolder.</summary>
public class ProjectDetailsDto : ProjectDto
{
    public List<ProjectNoteDto> Notes { get; set; } = [];
    public List<ProjectConversationDto> Conversations { get; set; } = [];
    public List<ProjectMeetingDto> Meetings { get; set; } = [];
    public List<ProjectTaskDto> Tasks { get; set; } = [];
    public List<ProjectDeliverableDto> Deliverables { get; set; } = [];
}
