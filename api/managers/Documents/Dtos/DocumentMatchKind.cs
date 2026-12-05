namespace api.Managers.Documents.Dtos;

/// <summary>Hvor godt et dokuments navn passer til det, brugeren sagde (step 62, DocumentNameMatcher).</summary>
public enum DocumentMatchKind
{
    /// <summary>Det samme navn eller den samme sti uden forskel på store og små bogstaver, mellemrum, bindestreger, tegn og endelse.</summary>
    Exact,

    /// <summary>Navnet ligner så meget og klart mere end de andre, at det er det, brugeren mente.</summary>
    Sure,

    /// <summary>Navnet ligner og kan foreslås, men brugeren skal spørges.</summary>
    Similar
}
