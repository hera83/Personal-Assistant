using api.Dtos.Notifications;
using api.Dtos.Realtime;
using api.Infrastructure.Authentication;
using api.Infrastructure.Realtime;
using api.Managers.Notifications.Interfaces;
using api.Repositories.NotificationSettings.Interfaces;
using api.Repositories.Notifications.Interfaces;
using api.Repositories.PushDevices.Interfaces;
using api.Services.WebPush.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Notifikationerne (step 19): listen, antallet af ulæste, læst og alle læst (antallet sendes til brugerens andre åbne sider), indstillingerne
/// for push og stille timer, appens offentlige VAPID-nøgle, brugerens enheder med push og Send test. Bruger-ejede.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.UserContext)]
public class NotificationsController(
    INotificationRepository notifications,
    INotificationSettingRepository notificationSettings,
    IPushDeviceRepository pushDevices,
    IWebPushService webPush,
    INotificationManager notificationManager,
    RealtimeConnections realtimeConnections,
    TimeProvider time) : ControllerBase
{
    /// <summary>De nyeste notifikationer først og antallet af ulæste.</summary>
    [HttpGet]
    public async Task<ActionResult<GetAllNotificationsResponseDto>> GetAll([FromQuery] GetAllNotificationsRequestDto request, CancellationToken cancellationToken)
    {
        var userId = UserContext.RequireUserId(User);
        var items = await notifications.GetForUserAsync(userId, request.Take, cancellationToken);
        return Ok(items.ToGetAllNotificationsResponseDto(await notifications.CountUnreadAsync(userId, cancellationToken)));
    }

    [HttpGet]
    public async Task<ActionResult<CountUnreadNotificationsResponseDto>> CountUnread(CancellationToken cancellationToken) =>
        Ok(NotificationsMapper.ToCountUnreadNotificationsResponseDto(await notifications.CountUnreadAsync(UserContext.RequireUserId(User), cancellationToken)));

    /// <summary>Markér som læst. Svaret har siden, notifikationen åbner, så web kan sende brugeren videre.</summary>
    [HttpPost("{id:guid}")]
    public async Task<ActionResult<MarkReadNotificationsResponseDto>> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        var userId = UserContext.RequireUserId(User);
        var notification = await notifications.MarkReadAsync(userId, id, time.GetUtcNow().UtcDateTime, cancellationToken);
        if (notification is null)
        {
            return NotFound();
        }

        return Ok(notification.ToMarkReadNotificationsResponseDto(await SendCountAsync(userId, cancellationToken)));
    }

    [HttpPost]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        var userId = UserContext.RequireUserId(User);
        await notifications.MarkAllReadAsync(userId, time.GetUtcNow().UtcDateTime, cancellationToken);
        await SendCountAsync(userId, cancellationToken);
        return NoContent();
    }

    [HttpGet]
    public async Task<ActionResult<GetSettingsNotificationsResponseDto>> GetSettings(CancellationToken cancellationToken) =>
        Ok((await notificationSettings.GetAsync(UserContext.RequireUserId(User), cancellationToken)).ToGetSettingsNotificationsResponseDto());

    /// <summary>Hele sættet: typerne uden push og de stille timer.</summary>
    [HttpPut]
    public async Task<IActionResult> UpdateSettings(UpdateSettingsNotificationsRequestDto request, CancellationToken cancellationToken)
    {
        await notificationSettings.SaveAsync(UserContext.RequireUserId(User), request.ToSaveNotificationSettingDto(), cancellationToken);
        return NoContent();
    }

    /// <summary>Appens offentlige VAPID-nøgle. Nøglerne laves første gang, hvis de ikke står i konfigurationen.</summary>
    [HttpGet]
    public ActionResult<GetPushConfigNotificationsResponseDto> GetPushConfig() =>
        Ok(NotificationsMapper.ToGetPushConfigNotificationsResponseDto(webPush.PublicKey));

    [HttpGet]
    public async Task<ActionResult<List<GetDevicesNotificationsResponseDto>>> GetDevices(CancellationToken cancellationToken) =>
        Ok((await pushDevices.GetForUserAsync(UserContext.RequireUserId(User), cancellationToken)).Select(x => x.ToGetDevicesNotificationsResponseDto()).ToList());

    /// <summary>Gemmer browserens abonnement. Kun kendte push-tjenester over https. En adresse, der findes, får de nye nøgler.</summary>
    [HttpPost]
    public async Task<ActionResult<RegisterDeviceNotificationsResponseDto>> RegisterDevice(RegisterDeviceNotificationsRequestDto request, CancellationToken cancellationToken) =>
        Ok((await pushDevices.RegisterAsync(UserContext.RequireUserId(User), request.ToRegisterPushDeviceDto(), cancellationToken))
            .ToRegisterDeviceNotificationsResponseDto());

    /// <summary>Browseren har slået push fra.</summary>
    [HttpPost]
    public async Task<IActionResult> UnregisterDevice(UnregisterDeviceNotificationsRequestDto request, CancellationToken cancellationToken) =>
        await pushDevices.DeleteByEndpointAsync(UserContext.RequireUserId(User), request.Endpoint.Trim(), cancellationToken) ? NoContent() : NotFound();

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteDevice(Guid id, CancellationToken cancellationToken) =>
        await pushDevices.DeleteAsync(UserContext.RequireUserId(User), id, cancellationToken) ? NoContent() : NotFound();

    /// <summary>En push til alle brugerens enheder uden om indstillingerne.</summary>
    [HttpPost]
    public async Task<ActionResult<SendTestNotificationsResponseDto>> SendTest(CancellationToken cancellationToken) =>
        Ok((await notificationManager.SendTestAsync(UserContext.RequireUserId(User), cancellationToken)).ToSendTestNotificationsResponseDto());

    /// <summary>Sender antallet af ulæste til brugerens åbne sider og giver det.</summary>
    private async Task<int> SendCountAsync(Guid userId, CancellationToken cancellationToken)
    {
        var unread = await notifications.CountUnreadAsync(userId, cancellationToken);
        await realtimeConnections.SendToUserAsync(userId, RealtimeMapper.ToNotificationCountMessageDto(unread), cancellationToken);
        return unread;
    }
}
