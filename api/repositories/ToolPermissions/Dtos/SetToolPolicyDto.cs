namespace api.Repositories.ToolPermissions.Dtos;

/// <summary>En administrators valg for et værktøj for alle brugere.</summary>
public class SetToolPolicyDto
{
    public string ToolName { get; set; } = string.Empty;
    public bool DisabledForAll { get; set; }
}
