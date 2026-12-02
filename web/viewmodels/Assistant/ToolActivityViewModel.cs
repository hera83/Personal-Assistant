namespace web.ViewModels.Assistant;

/// <summary>Et værktøjskald i et svar, som det vises i samtalen.</summary>
public class ToolActivityViewModel
{
    public string CallId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Navnet på den eksterne MCP-server, eller null for et indbygget værktøj (step 41).</summary>
    public string? Source { get; set; }

    public bool Ok { get; set; }

    /// <summary>"OK", "Afvist" eller "Fejlede".</summary>
    public string StatusText { get; set; } = string.Empty;

    /// <summary>Input som formateret JSON.</summary>
    public string ArgumentsText { get; set; } = string.Empty;

    /// <summary>Resultatet som formateret JSON, eller null.</summary>
    public string? ResultText { get; set; }

    public string? Error { get; set; }
}
