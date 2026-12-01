namespace web.ViewModels.Notifications;

/// <summary>Svaret til js/push.js: om enheden er meldt, og ellers fejlen.</summary>
public class RegisterDeviceResultNotificationsViewModel
{
    public bool Ok { get; set; }
    public string? Message { get; set; }
}
