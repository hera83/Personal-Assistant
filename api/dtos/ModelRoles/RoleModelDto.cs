namespace api.Dtos.ModelRoles;

/// <summary>En aktiveret model, som rollerne kan vælge.</summary>
public class RoleModelDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid AiServerId { get; set; }
    public string ServerName { get; set; } = string.Empty;
    public List<string> Capabilities { get; set; } = [];
    public int? ContextLength { get; set; }
    public bool FixedContext { get; set; }
    public bool CanKeepLoaded { get; set; }
}
