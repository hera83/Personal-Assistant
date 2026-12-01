using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Settings;

/// <summary>Fanen Soul / personlighed: personligheden i Markdown med forhåndsvisning og eksempel på prompt.</summary>
public class SoulSettingsViewModel
{
    [StringLength(8000, ErrorMessage = "Soul'en må højst være {1} tegn.")]
    [Display(Name = "Soul")]
    public string? Soul { get; set; }

    /// <summary>preview (vis eksempel på prompt uden at gemme), default (indsæt standard-Soul'en uden at gemme) eller tom (gem).</summary>
    public string? Command { get; set; }

    /// <summary>Det gemte navn, som eksemplet bygges med.</summary>
    public string AssistantName { get; set; } = string.Empty;

    public string DefaultSoul { get; set; } = string.Empty;

    /// <summary>Systembeskeden, når brugeren har bedt om eksemplet uden JavaScript.</summary>
    public string? PromptPreview { get; set; }

    public string? SavedText { get; set; }
    public string? Message { get; set; }
}
