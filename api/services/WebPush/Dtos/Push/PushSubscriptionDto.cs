namespace api.Services.WebPush.Dtos.Push;

/// <summary>En browsers abonnement: adressen hos push-tjenesten og nøglerne til krypteringen (base64url). Må aldrig logges.</summary>
public class PushSubscriptionDto
{
    public string Endpoint { get; set; } = string.Empty;
    public string P256dh { get; set; } = string.Empty;
    public string Auth { get; set; } = string.Empty;
}
