using System.ComponentModel.DataAnnotations;

namespace api.Dtos.AiServers;

public class EnableModelAiServersRequestDto
{
    [Required(ErrorMessage = "Vælg en model.")]
    [StringLength(300, ErrorMessage = "Modelnavnet må højst være {1} tegn.")]
    public string ModelName { get; set; } = string.Empty;

    /// <summary>Evner sat i hånden. Bruges kun, når serveren ikke selv oplyser modellens evner.</summary>
    public List<string> Capabilities { get; set; } = [];
}
