using api.Data.Models;

namespace api.Repositories.Projects.Dtos;

public class ProjectDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ProjectStatus Status { get; set; }
    public List<string> Tags { get; set; } = [];

    /// <summary>Projektets mappe "Projekter/&lt;navn&gt;", eller null, når den er slettet for altid.</summary>
    public Guid? FolderId { get; set; }

    /// <summary>Projektbeskrivelsen (step 66), eller null, før den er oprettet, eller når den er slettet for altid.</summary>
    public Guid? BriefFileId { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
