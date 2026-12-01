using System.ComponentModel.DataAnnotations;

namespace api.Dtos.AiServers;

public class CreateAiServersRequestDto
{
    [Required(ErrorMessage = "Skriv et navn.")]
    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>En servertype fra GetTypes, fx Ollama eller OpenAiCompatible.</summary>
    [Required(ErrorMessage = "Vælg en servertype.")]
    [StringLength(50)]
    public string ServerType { get; set; } = string.Empty;

    /// <summary>
    /// Serverens adresse. Tom for en indbygget server uden adresse (Piper). Manageren tjekker den for de andre typer.
    /// Nullable, så en tom adresse ikke afvises af den implicitte [Required] for strenge, der ikke er nullable.
    /// </summary>
    [StringLength(500, ErrorMessage = "Adressen må højst være {1} tegn.")]
    public string? BaseUrl { get; set; }

    /// <summary>Valgfri. Gemmes krypteret og vises aldrig igen.</summary>
    [StringLength(1000, ErrorMessage = "API-nøglen må højst være {1} tegn.")]
    public string? ApiKey { get; set; }

    [Range(5, 3600, ErrorMessage = "Timeout skal være mellem {1} og {2} sekunder.")]
    public int RequestTimeoutSeconds { get; set; } = 120;

    public bool IsActive { get; set; } = true;

    /// <summary>Må appen hente, opdatere og slette modeller på serveren? Slået fra som standard.</summary>
    public bool AllowModelManagement { get; set; }
}
