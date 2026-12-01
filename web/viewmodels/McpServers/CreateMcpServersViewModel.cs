using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.McpServers;

public class CreateMcpServersViewModel
{
    [Required(ErrorMessage = "Skriv et navn.")]
    [StringLength(100, ErrorMessage = "Navnet må højst være {1} tegn.")]
    [Display(Name = "Navn")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv adressen på MCP-serveren.")]
    [StringLength(500, ErrorMessage = "Adressen må højst være {1} tegn.")]
    [Display(Name = "Adresse")]
    public string BaseUrl { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Tokenet må højst være {1} tegn.")]
    [DataType(DataType.Password)]
    [Display(Name = "Token (valgfrit)")]
    public string? ApiKey { get; set; }

    [Range(5, 300, ErrorMessage = "Timeout skal være mellem {1} og {2} sekunder.")]
    [Display(Name = "Timeout i sekunder")]
    public int RequestTimeoutSeconds { get; set; } = 30;

    [Display(Name = "Aktiv")]
    public bool IsActive { get; set; } = true;

    /// <summary>Tokenet sendes aldrig tilbage til browseren og skal skrives igen, når formularen vises igen med en fejl.</summary>
    public bool ApiKeyMustBeRetyped { get; set; }
}
