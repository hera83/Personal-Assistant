using api.Repositories.Projects.Dtos;

namespace api.Managers.Projects.Dtos;

/// <summary>En ændring i projektbeskrivelsen (step 68): afsnittet, hvor mange punkter der kom til, og afsnittets tekst nu.</summary>
public class ProjectBriefUpdateResultDto
{
    public ProjectOutcome Outcome { get; set; }
    public ProjectDto? Project { get; set; }
    public string Path { get; set; } = string.Empty;
    public string Section { get; set; } = string.Empty;
    public int Added { get; set; }
    public bool Replaced { get; set; }

    /// <summary>Dokumentet blev ændret (punkterne stod der ikke allerede).</summary>
    public bool Changed { get; set; }

    public string SectionText { get; set; } = string.Empty;
    public string? Error { get; set; }
    public string? Field { get; set; }

    public static ProjectBriefUpdateResultDto Fail(ProjectOutcome outcome, string? error = null, string? field = null) =>
        new() { Outcome = outcome, Error = error, Field = field };
}
