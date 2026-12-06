namespace api.Managers.Projects.Dtos;

/// <summary>Hvor godt et projekts navn passer til det, brugeren sagde (step 68, ProjectNames).</summary>
public enum ProjectMatchKind
{
    /// <summary>Det samme navn uden forskel på store og små bogstaver, mellemrum og tegn.</summary>
    Exact,

    /// <summary>Navnet ligner så meget og klart mere end de andre, at det er det, brugeren mente.</summary>
    Sure,

    /// <summary>Navnet ligner og kan foreslås, men brugeren skal spørges.</summary>
    Similar
}
