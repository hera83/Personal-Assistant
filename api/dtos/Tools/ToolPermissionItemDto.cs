using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Tools;

public class ToolPermissionItemDto
{
    [Required(ErrorMessage = "Angiv værktøjets navn.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vælg en tilladelse.")]
    [AllowedValues("Allow", "Ask", "Off", ErrorMessage = "Tilladelsen skal være Allow, Ask eller Off.")]
    public string Mode { get; set; } = string.Empty;
}
