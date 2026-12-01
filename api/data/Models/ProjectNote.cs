namespace api.Data.Models;

/// <summary>En note i et projekt (step 18). Slettes med projektet.</summary>
public class ProjectNote : EntityBase
{
    public Guid ProjectId { get; set; }
    public string Text { get; set; } = string.Empty;
}
