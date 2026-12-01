using System.ComponentModel.DataAnnotations;

namespace api.Dtos.McpServers;

/// <summary>Administratorens valg for serverens værktøjer. Værktøjer, der ikke er med, ændres ikke.</summary>
public class UpdateToolsMcpServersRequestDto
{
    [Required]
    [MaxLength(200, ErrorMessage = "Der kan højst sendes {1} værktøjer.")]
    public List<McpToolChoiceDto> Tools { get; set; } = [];
}
