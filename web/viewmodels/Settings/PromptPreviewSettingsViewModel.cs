using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Settings;

/// <summary>Eksempel på prompt fra js/settings.js (JSON): Soul'en i editoren, før den er gemt.</summary>
public class PromptPreviewSettingsViewModel
{
    [StringLength(8000, ErrorMessage = "Soul'en må højst være {1} tegn.")]
    public string? Soul { get; set; }
}
