using api.Data.Models;

namespace api.Repositories.ToolPermissions.Dtos;

public class ToolPermissionDto
{
    public string ToolName { get; set; } = string.Empty;
    public ToolPermissionMode Mode { get; set; }
}
