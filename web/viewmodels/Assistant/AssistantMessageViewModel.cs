namespace web.ViewModels.Assistant;

public class AssistantMessageViewModel
{
    public Guid Id { get; set; }
    public bool IsUser { get; set; }

    /// <summary>Assistentens billede ved svarene, eller null for standardikonet.</summary>
    public string? AvatarUrl { get; set; }

    /// <summary>Brugerens tekst vises som tekst. Assistentens svar er Markdown, som js/assistant.js viser renset.</summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>"Stoppet", "Svaret fejlede" eller "Ikke færdigt" for et svar, der ikke blev færdigt. Ellers null.</summary>
    public string? StatusText { get; set; }

    public bool Failed { get; set; }

    /// <summary>Tidspunktet i lokal tid, fx "14.05".</summary>
    public string Time { get; set; } = string.Empty;

    /// <summary>Tidspunktet i UTC (ISO 8601) til &lt;time datetime&gt;.</summary>
    public string TimeUtc { get; set; } = string.Empty;

    /// <summary>Værktøjskaldene i svaret.</summary>
    public List<ToolActivityViewModel> ToolCalls { get; set; } = [];

    /// <summary>Linjen over de sammenfoldede værktøjskald, fx "Brugte Dexcom MCP, Lommeregner" (step 41). Tom uden kald.</summary>
    public string ToolSummary { get; set; } = string.Empty;

    /// <summary>Diagrammerne, svarets værktøjskald viste (step 96): hvert som JSON til js/chart.js, i den rækkefølge kaldene blev lavet.</summary>
    public List<string> Charts { get; set; } = [];

    /// <summary>Procesdiagrammerne, svarets værktøjskald viste (step 99): hvert som JSON til js/diagram.js, i den rækkefølge kaldene blev lavet. De står efter graferne i samme område.</summary>
    public List<string> Diagrams { get; set; } = [];

    /// <summary>Afsnittene fra dokumenterne, svaret fik med (kun assistentens beskeder).</summary>
    public List<MessageSourceViewModel> Sources { get; set; } = [];

    /// <summary>De vedhæftede filer (kun brugerens beskeder).</summary>
    public List<MessageAttachmentViewModel> Attachments { get; set; } = [];

    /// <summary>Brugerens besked er sagt med tale ind og har mærket "Sagt".</summary>
    public bool Spoken { get; set; }
}
