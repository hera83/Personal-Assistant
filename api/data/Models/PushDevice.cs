namespace api.Data.Models;

/// <summary>
/// Et push-abonnement på én enhed og browser (step 19): adressen hos browserens push-tjeneste og nøglerne til krypteringen (RFC 8291).
/// Hedder PushDevice, så det ikke forveksles med browserens PushSubscription. Bruger-ejet.
/// </summary>
public class PushDevice : EntityBase
{
    public Guid UserId { get; set; }

    /// <summary>Adressen hos push-tjenesten. Den er unik for enheden og må ikke logges.</summary>
    public string Endpoint { get; set; } = string.Empty;

    /// <summary>Browserens offentlige nøgle (P-256, base64url).</summary>
    public string P256dh { get; set; } = string.Empty;

    /// <summary>Browserens hemmelighed til krypteringen (16 bytes, base64url).</summary>
    public string Auth { get; set; } = string.Empty;

    /// <summary>Fx "Edge på Windows".</summary>
    public string Name { get; set; } = string.Empty;

    public DateTime? LastSuccessAt { get; set; }
    public DateTime? LastFailureAt { get; set; }
    public int FailureCount { get; set; }
}
