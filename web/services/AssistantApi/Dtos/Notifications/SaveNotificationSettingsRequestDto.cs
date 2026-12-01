namespace web.Services.AssistantApi.Dtos.Notifications;

/// <summary>Hele sættet: typerne uden push og de stille timer (begge eller ingen).</summary>
public class SaveNotificationSettingsRequestDto
{
    public List<string> DisabledPushKinds { get; set; } = [];
    public TimeOnly? QuietHoursFrom { get; set; }
    public TimeOnly? QuietHoursTo { get; set; }
}
