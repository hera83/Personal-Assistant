using System.ComponentModel.DataAnnotations;
using api.Services.WebPush;

namespace api.Dtos.Notifications;

/// <summary>Browserens abonnement fra PushManager.subscribe: adressen hos push-tjenesten og nøglerne (base64url) og et navn til enheden.</summary>
public class RegisterDeviceNotificationsRequestDto : IValidatableObject
{
    [Required(ErrorMessage = "Endpoint mangler.")]
    [StringLength(2048, ErrorMessage = "Endpoint må højst være {1} tegn.")]
    public string Endpoint { get; set; } = string.Empty;

    [Required(ErrorMessage = "P256dh mangler.")]
    [StringLength(200, ErrorMessage = "P256dh må højst være {1} tegn.")]
    public string P256dh { get; set; } = string.Empty;

    [Required(ErrorMessage = "Auth mangler.")]
    [StringLength(100, ErrorMessage = "Auth må højst være {1} tegn.")]
    public string Auth { get; set; } = string.Empty;

    /// <summary>Fx "Edge på Windows". Tomt giver "Enhed".</summary>
    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    public string? Name { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (WebPushHosts.Validate(Endpoint) is null)
        {
            yield return new ValidationResult("Adressen er ikke en kendt push-tjeneste over https.", [nameof(Endpoint)]);
        }

        if (!Base64Url.TryDecode(P256dh, out var key) || key.Length != 65 || key[0] != 0x04)
        {
            yield return new ValidationResult("P256dh skal være en P-256-nøgle på 65 bytes som base64url.", [nameof(P256dh)]);
        }

        if (!Base64Url.TryDecode(Auth, out var auth) || auth.Length != 16)
        {
            yield return new ValidationResult("Auth skal være 16 bytes som base64url.", [nameof(Auth)]);
        }
    }
}
