namespace web.Services.AssistantApi.Dtos.Notifications;

public class NotificationSettingsDto
{
    /// <summary>Typerne, der ikke giver push.</summary>
    public List<string> DisabledPushKinds { get; set; } = [];

    /// <summary>Stille timer i dansk tid. Begge eller ingen.</summary>
    public TimeOnly? QuietHoursFrom { get; set; }

    public TimeOnly? QuietHoursTo { get; set; }

    /// <summary>null, når brugeren ikke har gemt endnu.</summary>
    public DateTime? UpdatedAt { get; set; }
}
