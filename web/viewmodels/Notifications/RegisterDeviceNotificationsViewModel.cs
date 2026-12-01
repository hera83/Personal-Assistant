using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Notifications;

/// <summary>Browserens abonnement fra js/push.js (JSON). api tjekker adressen og nøglerne.</summary>
public class RegisterDeviceNotificationsViewModel
{
    [Required(ErrorMessage = "Abonnementet mangler.")]
    [StringLength(2048, ErrorMessage = "Adressen er for lang.")]
    public string Endpoint { get; set; } = string.Empty;

    [Required(ErrorMessage = "Abonnementet mangler.")]
    [StringLength(200, ErrorMessage = "Nøglen er for lang.")]
    public string P256dh { get; set; } = string.Empty;

    [Required(ErrorMessage = "Abonnementet mangler.")]
    [StringLength(100, ErrorMessage = "Nøglen er for lang.")]
    public string Auth { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "Navnet er for langt.")]
    public string? Name { get; set; }
}
