namespace api.Managers.Projects.Dtos;

/// <summary>Projektbeskrivelsen (step 66): filen og stien i dokumenterne, fx "Projekter/Vagtplanlægning/Projektbeskrivelse.md".</summary>
public class ProjectBriefFileDto
{
    public Guid FileId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;

    /// <summary>Filen blev oprettet nu (den fandtes ikke, var slettet eller lå uden for projektets mappe).</summary>
    public bool Created { get; set; }
}
