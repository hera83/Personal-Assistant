using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Notifications;

/// <summary>Indstillinger → Notifikationer: hvilke typer der giver push, de stille timer og enhederne med push.</summary>
public class SettingsNotificationsViewModel
{
    public List<PushKindViewModel> Kinds { get; set; } = [];

    [Display(Name = "Brug stille timer")]
    public bool QuietHours { get; set; }

    [RegularExpression("^([01][0-9]|2[0-3]):[0-5][0-9]$", ErrorMessage = "Skriv klokkeslættet som tt:mm.")]
    [Display(Name = "Fra")]
    public string? QuietHoursFrom { get; set; }

    [RegularExpression("^([01][0-9]|2[0-3]):[0-5][0-9]$", ErrorMessage = "Skriv klokkeslættet som tt:mm.")]
    [Display(Name = "Til")]
    public string? QuietHoursTo { get; set; }

    /// <summary>Kun til visning. Fyldes igen, når formularen vises med en fejl.</summary>
    public List<PushDeviceViewModel> Devices { get; set; } = [];

    /// <summary>"Sidst gemt …", eller null, når brugeren ikke har gemt endnu.</summary>
    public string? SavedText { get; set; }

    public string? Message { get; set; }
    public string? Error { get; set; }
}
