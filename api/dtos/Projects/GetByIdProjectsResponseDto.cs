namespace api.Dtos.Projects;

/// <summary>Projektet med noterne, samtalerne, møderne, opgaverne og leverancerne. Filerne hentes med Documents/GetFolder.</summary>
public class GetByIdProjectsResponseDto : ProjectItemDto
{
    /// <summary>Stien til projektbeskrivelsen (step 66), fx "Projekter/Vagtplanlægning/Projektbeskrivelse.md", eller null uden mappe.</summary>
    public string? BriefPath { get; set; }

    public List<ProjectNoteItemDto> Notes { get; set; } = [];
    public List<ProjectConversationItemDto> Conversations { get; set; } = [];
    public List<ProjectMeetingItemDto> Meetings { get; set; } = [];
    public List<ProjectTaskItemDto> Tasks { get; set; } = [];
    public List<ProjectDeliverableItemDto> Deliverables { get; set; } = [];
}
