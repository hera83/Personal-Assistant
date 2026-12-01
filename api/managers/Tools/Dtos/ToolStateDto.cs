using api.Data.Models;
using api.Tools;

namespace api.Managers.Tools.Dtos;

/// <summary>Et værktøj med brugerens tilladelse.</summary>
public class ToolStateDto
{
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>Hvor værktøjet kommer fra, fx navnet på en ekstern MCP-server. null for de indbyggede.</summary>
    public string? Source { get; set; }

    public ToolEffect Effect { get; set; }

    /// <summary>Standarden for værktøjet (Allow for Read, Ask for Change).</summary>
    public ToolPermissionMode DefaultMode { get; set; }

    /// <summary>Brugerens eget valg, eller null for standarden.</summary>
    public ToolPermissionMode? UserMode { get; set; }

    /// <summary>Tilladelsen, der gælder: Off, når en administrator har slået værktøjet fra for alle.</summary>
    public ToolPermissionMode Mode { get; set; }

    public bool DisabledForAll { get; set; }

    /// <summary>Spørger altid (ITool.AlwaysConfirm): kan kun være Spørg altid eller Slået fra.</summary>
    public bool AlwaysConfirm { get; set; }

    /// <summary>Navnene på de funktioner, modellen kan kalde.</summary>
    public List<string> Functions { get; set; } = [];
}
