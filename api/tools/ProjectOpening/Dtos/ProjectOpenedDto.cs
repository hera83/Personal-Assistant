namespace api.Tools.ProjectOpening.Dtos;

/// <summary>
/// Resultatet af Åbn projekt og Opret projekt (step 68): projektet med projektbeskrivelsen, de åbne opgaver, de nyeste noter og filerne, eller
/// (Opened = false) spørgsmålet til brugeren, når flere projekter ligner.
/// </summary>
public class ProjectOpenedDto
{
    public bool Opened { get; set; }
    public Guid? ProjectId { get; set; }
    public string? Project { get; set; }
    public string? Status { get; set; }
    public string? Description { get; set; }
    public string? Folder { get; set; }
    public string? BriefPath { get; set; }
    public string? Brief { get; set; }
    public List<string> OpenTasks { get; set; } = [];
    public List<string> Notes { get; set; } = [];
    public List<string> Files { get; set; } = [];
    public string? Question { get; set; }
    public List<string> Suggestions { get; set; } = [];
    public string Message { get; set; } = string.Empty;
}
