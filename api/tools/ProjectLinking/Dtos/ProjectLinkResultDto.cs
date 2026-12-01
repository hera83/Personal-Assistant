namespace api.Tools.ProjectLinking.Dtos;

public class ProjectLinkResultDto
{
    public Guid ProjectId { get; set; }
    public string Project { get; set; } = string.Empty;

    /// <summary>conversation eller meeting.</summary>
    public string Linked { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;
}
