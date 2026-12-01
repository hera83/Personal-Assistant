namespace api.Dtos.Notifications;

public class GetSettingsNotificationsResponseDto
{
    /// <summary>Typerne, der ikke giver push. Tom: alle giver push.</summary>
    public List<string> DisabledPushKinds { get; set; } = [];

    /// <summary>Stille timer i dansk tid, fx 22:00:00 til 07:00:00. Begge eller ingen.</summary>
    public TimeOnly? QuietHoursFrom { get; set; }

    public TimeOnly? QuietHoursTo { get; set; }

    /// <summary>null, når brugeren ikke har gemt endnu (standardværdierne).</summary>
    public DateTime? UpdatedAt { get; set; }
}
