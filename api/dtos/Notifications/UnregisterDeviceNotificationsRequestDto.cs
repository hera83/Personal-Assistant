using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Notifications;

/// <summary>Browseren slår push fra: abonnementets adresse.</summary>
public class UnregisterDeviceNotificationsRequestDto
{
    [Required(ErrorMessage = "Endpoint mangler.")]
    [StringLength(2048, ErrorMessage = "Endpoint må højst være {1} tegn.")]
    public string Endpoint { get; set; } = string.Empty;
}
