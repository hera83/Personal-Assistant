using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Tools;

public class ToolPolicyItemDto
{
    [Required(ErrorMessage = "Angiv værktøjets navn.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    public bool DisabledForAll { get; set; }
}
