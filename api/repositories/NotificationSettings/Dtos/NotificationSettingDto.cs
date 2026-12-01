using api.Data.Models;

namespace api.Repositories.NotificationSettings.Dtos;

public class NotificationSettingDto
{
    /// <summary>Typerne, der ikke giver push. Tom = alle giver push.</summary>
    public List<NotificationKind> DisabledPushKinds { get; set; } = [];

    public TimeOnly? QuietHoursFrom { get; set; }
    public TimeOnly? QuietHoursTo { get; set; }

    /// <summary>null, når brugeren ikke har gemt endnu (standardværdierne).</summary>
    public DateTime? UpdatedAt { get; set; }
}
