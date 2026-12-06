using api.Repositories.Deliverables.Dtos;
using api.Repositories.Meetings.Dtos;
using api.Repositories.Projects.Dtos;
using api.Repositories.TaskItems.Dtos;

namespace api.Managers.Projects.Dtos;

/// <summary>
/// Projektets indhold til værktøjet Vis projekt (step 69): projektet, mappen, projektbeskrivelsen, noterne (nyeste først), opgaverne (åbne og færdige,
/// også fra projektets møder, uden forslag, der ikke er bekræftet), filerne i mappen med undermapper, møderne, leverancerne og antallet af samtaler.
/// Kun navne og stier, aldrig filernes indhold.
/// </summary>
public class ProjectContentDto
{
    public ProjectDto Project { get; set; } = new();
    public string? FolderPath { get; set; }
    public ProjectBriefFileDto? Brief { get; set; }
    public List<ProjectNoteDto> Notes { get; set; } = [];
    public List<TaskItemDto> Tasks { get; set; } = [];
    public List<ProjectFileDto> Files { get; set; } = [];
    public int FileCount { get; set; }
    public List<MeetingListItemDto> Meetings { get; set; } = [];
    public List<DeliverableDto> Deliverables { get; set; } = [];
    public int ConversationCount { get; set; }

    /// <summary>Titlerne på de møder, opgaverne kommer fra.</summary>
    public Dictionary<Guid, string> MeetingTitles { get; set; } = [];
}
