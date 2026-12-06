namespace api.Tools.ProjectReading.Dtos;

/// <summary>
/// Resultatet af Vis projekt (step 69): projektet med projektbeskrivelsens sti, noterne, de åbne og færdige opgaver, filerne, møderne og
/// leverancerne som korte linjer til modellen. Aldrig filernes indhold.
/// </summary>
public class ProjectShownDto
{
    public Guid ProjectId { get; set; }
    public string Project { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<string> Tags { get; set; } = [];
    public string? Folder { get; set; }
    public string? BriefPath { get; set; }
    public List<string> Notes { get; set; } = [];
    public List<string> OpenTasks { get; set; } = [];
    public List<string> DoneTasks { get; set; } = [];
    public List<string> Files { get; set; } = [];
    public int FileCount { get; set; }
    public List<string> Meetings { get; set; } = [];
    public List<string> Deliverables { get; set; } = [];
    public int Conversations { get; set; }
    public string Message { get; set; } = string.Empty;
}
