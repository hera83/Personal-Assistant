namespace web.Services.AssistantApi.Dtos.ModelRoles;

public class RoleAssignmentDto
{
    public string Role { get; set; } = string.Empty;
    public Guid AiServerModelId { get; set; }
    public int ContextLength { get; set; }
    public string? KeepAlive { get; set; }
}
