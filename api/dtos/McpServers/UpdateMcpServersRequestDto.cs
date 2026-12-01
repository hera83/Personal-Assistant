using System.ComponentModel.DataAnnotations;

namespace api.Dtos.McpServers;

public class UpdateMcpServersRequestDto
{
    [Required(ErrorMessage = "Skriv et navn.")]
    [StringLength(100, ErrorMessage = "Navnet må højst være {1} tegn.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv adressen på MCP-serveren.")]
    [StringLength(500, ErrorMessage = "Adressen må højst være {1} tegn.")]
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Keep (behold), Replace (med NewApiKey) eller Clear. Et tomt felt i formularen betyder behold (connections.md regel 3).</summary>
    [AllowedValues("Keep", "Replace", "Clear", ErrorMessage = "ApiKeyChange skal være Keep, Replace eller Clear.")]
    public string ApiKeyChange { get; set; } = "Keep";

    [StringLength(2000, ErrorMessage = "Tokenet må højst være {1} tegn.")]
    public string? NewApiKey { get; set; }

    [Range(5, 300, ErrorMessage = "Timeout skal være mellem {1} og {2} sekunder.")]
    public int RequestTimeoutSeconds { get; set; } = 30;

    public bool IsActive { get; set; } = true;
}
