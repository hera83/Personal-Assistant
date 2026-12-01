namespace api.Dtos.Tools;

/// <summary>Et værktøj med brugerens tilladelse. De andre svar-DTO'er arver det.</summary>
public class ToolItemDto
{
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>Hvor værktøjet kommer fra, fx navnet på en ekstern MCP-server. null for de indbyggede.</summary>
    public string? Source { get; set; }

    /// <summary>Read (læser kun) eller Change (ændrer, sletter eller sender noget).</summary>
    public string Effect { get; set; } = string.Empty;

    /// <summary>Standarden: Allow for Read, Ask for Change.</summary>
    public string DefaultMode { get; set; } = string.Empty;

    /// <summary>Brugerens eget valg (Allow, Ask eller Off), eller null for standarden.</summary>
    public string? UserMode { get; set; }

    /// <summary>Tilladelsen, der gælder.</summary>
    public string Mode { get; set; } = string.Empty;

    public bool DisabledForAll { get; set; }

    /// <summary>Spørger altid, fordi værktøjet sender eller sletter noget uden for appen (step 20). Kan kun være Ask eller Off.</summary>
    public bool AlwaysConfirm { get; set; }

    public List<string> Functions { get; set; } = [];
}
