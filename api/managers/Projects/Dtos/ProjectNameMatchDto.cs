using api.Repositories.Projects.Dtos;

namespace api.Managers.Projects.Dtos;

/// <summary>Et projekt, hvis navn passer til eller ligner det, brugeren sagde (step 68).</summary>
public class ProjectNameMatchDto
{
    public ProjectDto Project { get; set; } = new();
    public ProjectMatchKind Kind { get; set; }

    /// <summary>Fra 0 til 1, 1 for det samme navn.</summary>
    public double Score { get; set; }
}
