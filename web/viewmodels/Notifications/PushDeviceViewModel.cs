namespace web.ViewModels.Notifications;

public class PushDeviceViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>SHA-256 af adressen som base64url, så js/notification-settings.js kan markere denne enhed.</summary>
    public string EndpointHash { get; set; } = string.Empty;

    public string AddedText { get; set; } = string.Empty;
    public string StatusText { get; set; } = string.Empty;
    public bool Failing { get; set; }
}
