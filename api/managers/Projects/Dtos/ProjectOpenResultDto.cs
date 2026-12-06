namespace api.Managers.Projects.Dtos;

/// <summary>Et projekt, der er åbnet i en samtale (step 68): det, assistenten arbejder ud fra, og om samtalen blev knyttet til projektet nu.</summary>
public class ProjectOpenResultDto
{
    public ProjectOutcome Outcome { get; set; }
    public ProjectMaterialDto? Material { get; set; }

    /// <summary>Samtalen blev knyttet til projektet nu (den hørte ikke til det i forvejen).</summary>
    public bool Linked { get; set; }

    public string? Error { get; set; }
    public string? Field { get; set; }
}
