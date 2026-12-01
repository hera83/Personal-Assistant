using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Notifications;

/// <summary>Browseren har slået push fra (JSON fra js/push.js).</summary>
public class UnregisterDeviceNotificationsViewModel
{
    [Required(ErrorMessage = "Adressen mangler.")]
    [StringLength(2048, ErrorMessage = "Adressen er for lang.")]
    public string Endpoint { get; set; } = string.Empty;
}
