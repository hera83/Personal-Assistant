namespace web.ViewModels.ModelRoles;

/// <summary>Resultatet af Test modeller for én rolle (også som JSON til js/model-roles.js).</summary>
public class RoleTestResultViewModel
{
    public string Role { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public bool Ok { get; set; }
    public string? Error { get; set; }
    public string SecondsText { get; set; } = string.Empty;
    public string? LoadText { get; set; }
    public string? TokensPerSecondText { get; set; }
    public string? ContextText { get; set; }
    public string? VramText { get; set; }
    public bool? FullyInVram { get; set; }

    /// <summary>Rollen Samtale: kaldte modellen testværktøjet? null, når den ikke kan bruge værktøjer.</summary>
    public bool? ToolsOk { get; set; }

    /// <summary>"Kalder værktøjer", "Kaldte ikke værktøjet" eller null.</summary>
    public string? ToolsText { get; set; }

    /// <summary>Rollen Tale ind: "Hørte: »…«", ellers null.</summary>
    public string? TranscriptText { get; set; }
}
