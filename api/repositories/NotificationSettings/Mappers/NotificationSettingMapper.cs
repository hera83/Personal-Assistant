using api.Data.Models;
using api.Repositories.NotificationSettings.Dtos;

namespace api.Repositories.NotificationSettings.Mappers;

public static class NotificationSettingMapper
{
    /// <summary>Navnene i kolonnen er NotificationKind. Ukendte navne (fx fra en ældre version) springes over.</summary>
    public static NotificationSettingDto ToDto(this NotificationSetting entity) => new()
    {
        DisabledPushKinds = [.. entity.DisabledPushKinds
            .Select(x => Enum.TryParse<NotificationKind>(x, out var kind) ? kind : (NotificationKind?)null)
            .OfType<NotificationKind>()],
        QuietHoursFrom = entity.QuietHoursFrom,
        QuietHoursTo = entity.QuietHoursTo,
        UpdatedAt = entity.UpdatedAt
    };

    public static void ApplyTo(this SaveNotificationSettingDto dto, NotificationSetting entity)
    {
        entity.DisabledPushKinds = [.. dto.DisabledPushKinds.Distinct().Order().Select(x => x.ToString())];
        entity.QuietHoursFrom = dto.QuietHoursFrom;
        entity.QuietHoursTo = dto.QuietHoursTo;
    }
}
