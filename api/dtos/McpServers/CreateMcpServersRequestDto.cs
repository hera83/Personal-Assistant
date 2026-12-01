using System.ComponentModel.DataAnnotations;

namespace api.Dtos.McpServers;

public class CreateMcpServersRequestDto
{
    /// <summary>Navnet, brugerne ser ved serverens værktøjer, fx "Home Assistant". Unikt.</summary>
    [Required(ErrorMessage = "Skriv et navn.")]
    [StringLength(100, ErrorMessage = "Navnet må højst være {1} tegn.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Hele adressen på MCP-endpointet (Streamable HTTP), fx http://homeassistant:8123/api/mcp.</summary>
    [Required(ErrorMessage = "Skriv adressen på MCP-serveren.")]
    [StringLength(500, ErrorMessage = "Adressen må højst være {1} tegn.")]
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Valgfrit token, der sendes som Authorization: Bearer. Gemmes krypteret og vises aldrig igen.</summary>
    [StringLength(2000, ErrorMessage = "Tokenet må højst være {1} tegn.")]
    public string? ApiKey { get; set; }

    [Range(5, 300, ErrorMessage = "Timeout skal være mellem {1} og {2} sekunder.")]
    public int RequestTimeoutSeconds { get; set; } = 30;

    public bool IsActive { get; set; } = true;
}
