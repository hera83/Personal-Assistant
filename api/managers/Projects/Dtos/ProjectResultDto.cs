namespace api.Managers.Projects.Dtos;

public class ProjectResultDto
{
    public ProjectOutcome Outcome { get; set; }
    public ProjectSummaryDto? Project { get; set; }
    public string? Error { get; set; }
    public string? Field { get; set; }

    public static ProjectResultDto Fail(ProjectOutcome outcome, string? error = null, string? field = null) =>
        new() { Outcome = outcome, Error = error, Field = field };
}
