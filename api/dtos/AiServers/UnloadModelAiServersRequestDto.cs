using System.ComponentModel.DataAnnotations;

namespace api.Dtos.AiServers;

public class UnloadModelAiServersRequestDto
{
    [Required(ErrorMessage = "Vælg en model.")]
    [StringLength(300, ErrorMessage = "Modelnavnet må højst være {1} tegn.")]
    public string ModelName { get; set; } = string.Empty;
}
