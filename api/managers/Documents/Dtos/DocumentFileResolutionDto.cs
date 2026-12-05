namespace api.Managers.Documents.Dtos;

/// <summary>
/// Den fil, en sti eller et navn fører til (step 62, DocumentLookup.Resolve): File, når stien eller navnet passer (Exact) eller ligner så meget,
/// at det er sikkert (Sure). Ellers er File null, og Suggestions har de dokumenter, der ligner (tom, når intet ligner).
/// </summary>
public class DocumentFileResolutionDto
{
    public DocumentNameMatchDto? File { get; set; }
    public List<DocumentNameMatchDto> Suggestions { get; set; } = [];

    public bool IsFound => File is not null;

    /// <summary>Filen blev fundet, fordi navnet ligner, og ikke fordi stien eller navnet passer. Det skal siges til brugeren.</summary>
    public bool IsGuess => File?.Kind == DocumentMatchKind.Sure;
}
