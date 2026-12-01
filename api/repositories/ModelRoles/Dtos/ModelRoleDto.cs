namespace api.Repositories.ModelRoles.Dtos;

/// <summary>En modelrolle med modellen og serveren, den peger på.</summary>
public class ModelRoleDto
{
    public Guid Id { get; set; }
    public string Role { get; set; } = string.Empty;
    public Guid AiServerModelId { get; set; }
    public string ModelName { get; set; } = string.Empty;
    public Guid AiServerId { get; set; }
    public int ContextLength { get; set; }
    public string? KeepAlive { get; set; }
    public DateTime UpdatedAt { get; set; }
}
