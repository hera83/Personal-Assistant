using api.Data.Models;

namespace api.Repositories.NotificationSettings.Dtos;

public class SaveNotificationSettingDto
{
    public List<NotificationKind> DisabledPushKinds { get; set; } = [];
    public TimeOnly? QuietHoursFrom { get; set; }
    public TimeOnly? QuietHoursTo { get; set; }
}
