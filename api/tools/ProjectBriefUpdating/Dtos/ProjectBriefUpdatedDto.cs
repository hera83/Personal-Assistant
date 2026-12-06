namespace api.Tools.ProjectBriefUpdating.Dtos;

/// <summary>Resultatet af Opdatér projektbeskrivelsen (step 68): afsnittet, hvad der skete, og afsnittets tekst nu.</summary>
public class ProjectBriefUpdatedDto
{
    public string Project { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string Section { get; set; } = string.Empty;
    public int Added { get; set; }
    public bool Replaced { get; set; }
    public string SectionText { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
