using api.Services.WebPush.Dtos.Push;

namespace api.Services.WebPush.Interfaces;

public interface IWebPushService
{
    /// <summary>Appens offentlige VAPID-nøgle (base64url), som browseren abonnerer med (applicationServerKey).</summary>
    string PublicKey { get; }

    /// <summary>
    /// Sender en krypteret besked til abonnementet. Expired, når push-tjenesten siger, at abonnementet er udløbet. Andre fejl kastes som
    /// WebPushException med statuskoden efter services.md regel 15.
    /// </summary>
    Task<SendPushResult> SendAsync(PushSubscriptionDto subscription, PushMessageDto message, CancellationToken cancellationToken = default);
}
