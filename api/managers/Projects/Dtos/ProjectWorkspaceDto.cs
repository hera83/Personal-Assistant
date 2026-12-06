using api.Repositories.Conversations.Dtos;
using api.Repositories.Deliverables.Dtos;
using api.Repositories.Meetings.Dtos;
using api.Repositories.Projects.Dtos;
using api.Repositories.TaskItems.Dtos;

namespace api.Managers.Projects.Dtos;

/// <summary>Alt om et projekt til projektsiden: noter, samtaler, møder, opgaver og leverancer. Filerne hentes fra dokumenterne.</summary>
public class ProjectWorkspaceDto
{
    public ProjectSummaryDto Summary { get; set; } = new();
    public List<ProjectNoteDto> Notes { get; set; } = [];
    public List<ConversationListItemDto> Conversations { get; set; } = [];
    public List<MeetingListItemDto> Meetings { get; set; } = [];
    public List<TaskItemDto> Tasks { get; set; } = [];
    public List<DeliverableDto> Deliverables { get; set; } = [];

    /// <summary>Titlerne på de møder, projektets opgaver kommer fra.</summary>
    public Dictionary<Guid, string> MeetingTitles { get; set; } = [];

    /// <summary>Projektbeskrivelsen (step 66), eller null, når projektet ikke har en mappe.</summary>
    public ProjectBriefFileDto? Brief { get; set; }
}
