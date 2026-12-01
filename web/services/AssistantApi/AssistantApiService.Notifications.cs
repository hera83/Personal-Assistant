using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Notifications;

namespace web.Services.AssistantApi;

/// <summary>Notifikationerne (api's NotificationsController, step 19): listen, læst, indstillingerne, appens VAPID-nøgle, enhederne og Send test.</summary>
public partial class AssistantApiService
{
    public Task<ApiResult<NotificationListDto>> GetNotificationsAsync(int take, CancellationToken cancellationToken = default) =>
        SendAsync<NotificationListDto>(HttpMethod.Get, $"Notifications/GetAll?take={take}", null, cancellationToken);

    public Task<ApiResult<UnreadCountDto>> CountUnreadNotificationsAsync(CancellationToken cancellationToken = default) =>
        SendAsync<UnreadCountDto>(HttpMethod.Get, "Notifications/CountUnread", null, cancellationToken);

    public Task<ApiResult<MarkReadResultDto>> MarkNotificationReadAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<MarkReadResultDto>(HttpMethod.Post, $"Notifications/MarkRead/{id}", null, cancellationToken);

    public async Task<ApiResult> MarkAllNotificationsReadAsync(CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Post, "Notifications/MarkAllRead", null, cancellationToken);

    public Task<ApiResult<NotificationSettingsDto>> GetNotificationSettingsAsync(CancellationToken cancellationToken = default) =>
        SendAsync<NotificationSettingsDto>(HttpMethod.Get, "Notifications/GetSettings", null, cancellationToken);

    public async Task<ApiResult> SaveNotificationSettingsAsync(SaveNotificationSettingsRequestDto request, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Put, "Notifications/UpdateSettings", request, cancellationToken);

    public Task<ApiResult<PushConfigDto>> GetPushConfigAsync(CancellationToken cancellationToken = default) =>
        SendAsync<PushConfigDto>(HttpMethod.Get, "Notifications/GetPushConfig", null, cancellationToken);

    public Task<ApiResult<List<PushDeviceDto>>> GetPushDevicesAsync(CancellationToken cancellationToken = default) =>
        SendAsync<List<PushDeviceDto>>(HttpMethod.Get, "Notifications/GetDevices", null, cancellationToken);

    public Task<ApiResult<PushDeviceDto>> RegisterPushDeviceAsync(RegisterPushDeviceRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<PushDeviceDto>(HttpMethod.Post, "Notifications/RegisterDevice", request, cancellationToken);

    public async Task<ApiResult> UnregisterPushDeviceAsync(UnregisterPushDeviceRequestDto request, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Post, "Notifications/UnregisterDevice", request, cancellationToken);

    public async Task<ApiResult> DeletePushDeviceAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"Notifications/DeleteDevice/{id}", null, cancellationToken);

    public Task<ApiResult<SendTestPushResultDto>> SendTestPushAsync(CancellationToken cancellationToken = default) =>
        SendAsync<SendTestPushResultDto>(HttpMethod.Post, "Notifications/SendTest", null, cancellationToken);
}
