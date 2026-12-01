namespace web.Services.AssistantApi.Dtos.Tools;

/// <summary>Et værktøj med brugerens tilladelse (GET Tools/GetAll).</summary>
public class ToolDto
{
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>Hvor værktøjet kommer fra, fx navnet på en ekstern MCP-server. null for de indbyggede.</summary>
    public string? Source { get; set; }

    /// <summary>Read (læser kun) eller Change (ændrer, sletter eller sender noget).</summary>
    public string Effect { get; set; } = string.Empty;

    /// <summary>Allow, Ask eller Off (ToolModes).</summary>
    public string DefaultMode { get; set; } = string.Empty;

    public string? UserMode { get; set; }
    public string Mode { get; set; } = string.Empty;

    /// <summary>Spørger altid (step 20): kan kun være Ask eller Off.</summary>
    public bool AlwaysConfirm { get; set; }
    public bool DisabledForAll { get; set; }
    public List<string> Functions { get; set; } = [];
}
