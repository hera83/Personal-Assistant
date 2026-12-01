namespace api.Tools.ProjectSearching.Dtos;

/// <summary>Et projekt, Find projekt fandt (step 18).</summary>
public class ProjectHitDto
{
    public Guid ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>active, on_hold eller completed.</summary>
    public string Status { get; set; } = string.Empty;

    public List<string> Tags { get; set; } = [];

    /// <summary>Mappen med projektets filer, fx "Projekter/Kundeportal".</summary>
    public string? Folder { get; set; }

    public int Conversations { get; set; }
    public int Meetings { get; set; }
    public int OpenTasks { get; set; }
}
