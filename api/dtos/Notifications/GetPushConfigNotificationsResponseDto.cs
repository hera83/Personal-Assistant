namespace api.Dtos.Notifications;

public class GetPushConfigNotificationsResponseDto
{
    /// <summary>Appens offentlige VAPID-nøgle (base64url), som browseren abonnerer med (applicationServerKey).</summary>
    public string PublicKey { get; set; } = string.Empty;
}
