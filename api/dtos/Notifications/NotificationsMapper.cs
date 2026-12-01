using api.Data.Models;
using api.Managers.Notifications.Dtos;
using api.Repositories.NotificationSettings.Dtos;
using api.Repositories.Notifications.Dtos;
using api.Repositories.PushDevices.Dtos;

namespace api.Dtos.Notifications;

public static class NotificationsMapper
{
    public static GetAllNotificationsResponseDto ToGetAllNotificationsResponseDto(this List<NotificationDto> notifications, int unreadCount) => new()
    {
        Items = notifications.Select(x => new NotificationItemDto
        {
            Id = x.Id,
            Kind = x.Kind.ToString(),
            Title = x.Title,
            Body = x.Body,
            Url = x.Url,
            ForAdmins = x.Audience == NotificationAudience.Admins,
            ReadAt = x.ReadAt,
            CreatedAt = x.CreatedAt
        }).ToList(),
        UnreadCount = unreadCount
    };

    public static CountUnreadNotificationsResponseDto ToCountUnreadNotificationsResponseDto(int unreadCount) => new() { UnreadCount = unreadCount };

    public static MarkReadNotificationsResponseDto ToMarkReadNotificationsResponseDto(this NotificationDto notification, int unreadCount) => new()
    {
        Id = notification.Id,
        Url = notification.Url,
        UnreadCount = unreadCount
    };

    public static GetSettingsNotificationsResponseDto ToGetSettingsNotificationsResponseDto(this NotificationSettingDto settings) => new()
    {
        DisabledPushKinds = settings.DisabledPushKinds.Select(x => x.ToString()).ToList(),
        QuietHoursFrom = settings.QuietHoursFrom,
        QuietHoursTo = settings.QuietHoursTo,
        UpdatedAt = settings.UpdatedAt
    };

    public static SaveNotificationSettingDto ToSaveNotificationSettingDto(this UpdateSettingsNotificationsRequestDto request) => new()
    {
        DisabledPushKinds = request.DisabledPushKinds.Select(Enum.Parse<NotificationKind>).Distinct().ToList(),
        QuietHoursFrom = request.QuietHoursFrom,
        QuietHoursTo = request.QuietHoursTo
    };

    public static GetPushConfigNotificationsResponseDto ToGetPushConfigNotificationsResponseDto(string publicKey) => new() { PublicKey = publicKey };

    public static GetDevicesNotificationsResponseDto ToGetDevicesNotificationsResponseDto(this PushDeviceDto device) => new()
    {
        Id = device.Id,
        Name = device.Name,
        EndpointHash = device.EndpointHash,
        CreatedAt = device.CreatedAt,
        LastSuccessAt = device.LastSuccessAt,
        LastFailureAt = device.LastFailureAt,
        FailureCount = device.FailureCount
    };

    public static RegisterPushDeviceDto ToRegisterPushDeviceDto(this RegisterDeviceNotificationsRequestDto request) => new()
    {
        Endpoint = request.Endpoint.Trim(),
        P256dh = request.P256dh.Trim(),
        Auth = request.Auth.Trim(),
        Name = string.IsNullOrWhiteSpace(request.Name) ? "Enhed" : request.Name.Trim()
    };

    public static RegisterDeviceNotificationsResponseDto ToRegisterDeviceNotificationsResponseDto(this PushDeviceDto device) => new()
    {
        Id = device.Id,
        Name = device.Name,
        EndpointHash = device.EndpointHash,
        CreatedAt = device.CreatedAt
    };

    public static SendTestNotificationsResponseDto ToSendTestNotificationsResponseDto(this SendTestResultDto result) => new()
    {
        Devices = result.Devices,
        Sent = result.Sent,
        Expired = result.Expired,
        Failed = result.Failed,
        Errors = result.Errors
    };
}
