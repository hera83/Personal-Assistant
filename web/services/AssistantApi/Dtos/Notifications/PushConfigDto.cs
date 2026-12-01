namespace web.Services.AssistantApi.Dtos.Notifications;

public class PushConfigDto
{
    /// <summary>Appens offentlige VAPID-nøgle (base64url), som browseren abonnerer med.</summary>
    public string PublicKey { get; set; } = string.Empty;
}
