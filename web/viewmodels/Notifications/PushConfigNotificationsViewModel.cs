namespace web.ViewModels.Notifications;

/// <summary>Appens offentlige VAPID-nøgle (JSON til js/push.js).</summary>
public class PushConfigNotificationsViewModel
{
    public string PublicKey { get; set; } = string.Empty;
}
