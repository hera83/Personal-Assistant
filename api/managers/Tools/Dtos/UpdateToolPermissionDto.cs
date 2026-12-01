using api.Data.Models;

namespace api.Managers.Tools.Dtos;

public class UpdateToolPermissionDto
{
    public string Name { get; set; } = string.Empty;
    public ToolPermissionMode Mode { get; set; }
}
