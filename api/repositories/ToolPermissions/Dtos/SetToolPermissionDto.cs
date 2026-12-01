using api.Data.Models;

namespace api.Repositories.ToolPermissions.Dtos;

public class SetToolPermissionDto
{
    public string ToolName { get; set; } = string.Empty;

    /// <summary>Brugerens valg, eller null for standarden (rækken fjernes).</summary>
    public ToolPermissionMode? Mode { get; set; }
}
