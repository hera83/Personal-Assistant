using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Settings;

/// <summary>Fanen Privatliv og data.</summary>
public class PrivacySettingsViewModel
{
    [Display(Name = "Gem samtalehistorik")]
    public bool SaveConversationHistory { get; set; }

    [Display(Name = "Læring og hukommelse")]
    public bool LearningAndMemory { get; set; }

    [Display(Name = "Brug af dokumenter i svar")]
    public bool UseDocumentsInAnswers { get; set; }

    public string? SavedText { get; set; }
    public string? Message { get; set; }
}
