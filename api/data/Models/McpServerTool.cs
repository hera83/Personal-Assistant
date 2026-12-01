namespace api.Data.Models;

/// <summary>
/// Et værktøj på en MCP-server, som serveren meldte det ved seneste Test forbindelse eller statustjek, og administratorens valg.
/// Ejes af serveren (repositories.md regel 4). Beskrivelsen og skemaet kommer fra serveren og er indhold udefra.
/// </summary>
public class McpServerTool : EntityBase
{
    public Guid McpServerId { get; set; }

    public McpServer? McpServer { get; set; }

    /// <summary>Værktøjets navn på serveren, fx "HassTurnOn". Unikt pr. server.</summary>
    public string Name { get; set; } = string.Empty;

    public string? Title { get; set; }

    public string Description { get; set; } = string.Empty;

    /// <summary>JSON-skemaet for argumenterne, som serveren sendte det.</summary>
    public string InputSchemaJson { get; set; } = "{\"type\":\"object\"}";

    /// <summary>Serverens egen markering af, at værktøjet kun læser (readOnlyHint). Kun en hjælp til administratoren.</summary>
    public bool ReadOnlyHint { get; set; }

    /// <summary>Administratoren har aktiveret værktøjet, så assistenten kan bruge det.</summary>
    public bool IsEnabled { get; set; }

    /// <summary>Administratoren har markeret værktøjet som kun læsning, så det kører uden bekræftelse som standard.</summary>
    public bool IsReadOnly { get; set; }

    /// <summary>Var med i serverens seneste liste. Værktøjer, der forsvinder, bliver stående, men bruges ikke.</summary>
    public bool IsAvailable { get; set; } = true;

    /// <summary>SHA-256 af beskrivelsen og skemaet, så en ændring på serveren kan opdages.</summary>
    public string DefinitionHash { get; set; } = string.Empty;

    /// <summary>Serveren har ændret beskrivelsen eller skemaet, efter værktøjet blev aktiveret. Det er slået fra, til det aktiveres igen.</summary>
    public bool ChangedByServer { get; set; }
}
