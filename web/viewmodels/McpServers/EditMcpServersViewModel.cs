using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.McpServers;

public class EditMcpServersViewModel
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Skriv et navn.")]
    [StringLength(100, ErrorMessage = "Navnet må højst være {1} tegn.")]
    [Display(Name = "Navn")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv adressen på MCP-serveren.")]
    [StringLength(500, ErrorMessage = "Adressen må højst være {1} tegn.")]
    [Display(Name = "Adresse")]
    public string BaseUrl { get; set; } = string.Empty;

    public bool HasApiKey { get; set; }

    [StringLength(2000, ErrorMessage = "Tokenet må højst være {1} tegn.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nyt token")]
    public string? NewApiKey { get; set; }

    [Display(Name = "Ryd det gemte token")]
    public bool ClearApiKey { get; set; }

    [Range(5, 300, ErrorMessage = "Timeout skal være mellem {1} og {2} sekunder.")]
    [Display(Name = "Timeout i sekunder")]
    public int RequestTimeoutSeconds { get; set; } = 30;

    [Display(Name = "Aktiv")]
    public bool IsActive { get; set; } = true;

    public bool ApiKeyMustBeRetyped { get; set; }
    public McpServerStatusViewModel Status { get; set; } = new();
    public string? Message { get; set; }
    public string? Error { get; set; }
}
