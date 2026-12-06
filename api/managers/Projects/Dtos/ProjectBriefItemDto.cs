namespace api.Managers.Projects.Dtos;

/// <summary>Et punkt til projektbeskrivelsen fra baggrundsjobbet (step 70): afsnittet, som skabelonen kalder det, og teksten.</summary>
public class ProjectBriefItemDto
{
    public string Section { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
}
