using System.ComponentModel.DataAnnotations;

namespace api.Dtos.AiServers;

public class DetectAiServersRequestDto
{
    [Required(ErrorMessage = "Skriv serverens adresse.")]
    [StringLength(500, ErrorMessage = "Adressen må højst være {1} tegn.")]
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Kun hvis serveren kræver en nøgle. Bruges til forsøget og gemmes ikke.</summary>
    [StringLength(1000, ErrorMessage = "API-nøglen må højst være {1} tegn.")]
    public string? ApiKey { get; set; }
}
