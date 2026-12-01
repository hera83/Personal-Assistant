using Microsoft.AspNetCore.Mvc;
using web.Extensions;
using web.Infrastructure.Authentication;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.Notifications;

namespace web.Controllers;

/// <summary>
/// Notifikationer (step 19): listen med læst og alle læst, siden, en push åbner (læst med POST og videre til notifikationens side), antallet til
/// klokken, fanen Notifikationer under Indstillinger (push pr. type og stille timer), enhederne med push og Send test. js/push.js melder
/// browserens abonnement med RegisterDevice og UnregisterDevice (JSON).
/// </summary>
public class NotificationsController(IAssistantApiService assistantApi) : Controller
{
    public const string MessageKey = "Notifications.Message";
    public const string ErrorKey = "Notifications.Error";

    /// <summary>Så mange af de nyeste vises på listen.</summary>
    public const int ListSize = 100;

    private bool IsAdmin => User.IsInRole(UserClaimTypes.AdminRole);

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(Value(await assistantApi.GetNotificationsAsync(ListSize, cancellationToken))
            .ToIndexNotificationsViewModel(DateTime.UtcNow, TempData[MessageKey] as string, TempData[ErrorKey] as string));

    /// <summary>Antallet af ulæste til klokken i menuen (JSON til js/notifications.js).</summary>
    [HttpGet]
    public async Task<IActionResult> Count(CancellationToken cancellationToken) =>
        Json(Value(await assistantApi.CountUnreadNotificationsAsync(cancellationToken)).ToCountNotificationsViewModel());

    /// <summary>Siden, en push åbner. Den sender formularen af sig selv (js/notification-open.js), så læst sker med POST.</summary>
    [HttpGet]
    public IActionResult Open(Guid id) => View(new OpenNotificationsViewModel { Id = id });

    /// <summary>Markerer notifikationen som læst og åbner dens side. Kun sider i appen.</summary>
    [HttpPost]
    public async Task<IActionResult> Open(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.MarkNotificationReadAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            TempData[ErrorKey] = "Notifikationen findes ikke længere.";
            return RedirectToAction(nameof(Index));
        }

        var url = Value(result).Url;
        return !string.IsNullOrEmpty(url) && Url.IsLocalUrl(url) ? LocalRedirect(url) : RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        Value(await assistantApi.MarkAllNotificationsReadAsync(cancellationToken));
        TempData[MessageKey] = "Alle notifikationer er markeret som læst.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Indstillinger → Notifikationer.</summary>
    [HttpGet]
    public async Task<IActionResult> Settings(CancellationToken cancellationToken)
    {
        var settings = Value(await assistantApi.GetNotificationSettingsAsync(cancellationToken));
        var devices = Value(await assistantApi.GetPushDevicesAsync(cancellationToken));
        return View(settings.ToSettingsNotificationsViewModel(devices, IsAdmin, DateTime.UtcNow, TempData[MessageKey] as string, TempData[ErrorKey] as string));
    }

    [HttpPost]
    public async Task<IActionResult> Settings(SettingsNotificationsViewModel model, CancellationToken cancellationToken)
    {
        if (model.QuietHoursError() is { } quietHours)
        {
            ModelState.AddModelError(quietHours.Field, quietHours.Message);
        }

        if (ModelState.IsValid)
        {
            var result = await assistantApi.SaveNotificationSettingsAsync(model.ToSaveNotificationSettingsRequestDto(IsAdmin), cancellationToken);
            if (result.IsSuccess)
            {
                TempData[MessageKey] = "Indstillingerne for notifikationer er gemt.";
                return RedirectToAction(nameof(Settings));
            }

            if (result.Outcome != ApiOutcome.BadRequest)
            {
                Value(result);
            }

            ModelState.AddErrors(result.Errors, [nameof(model.QuietHoursFrom), nameof(model.QuietHoursTo)]);
        }

        var saved = Value(await assistantApi.GetNotificationSettingsAsync(cancellationToken));
        var devices = Value(await assistantApi.GetPushDevicesAsync(cancellationToken));
        return View(model.WithDisplay(devices, IsAdmin, DateTime.UtcNow, saved.ToSettingsNotificationsViewModel(devices, IsAdmin, DateTime.UtcNow, null, null).SavedText));
    }

    /// <summary>Appens offentlige VAPID-nøgle (JSON til js/push.js).</summary>
    [HttpGet]
    public async Task<IActionResult> PushConfig(CancellationToken cancellationToken) =>
        Json(Value(await assistantApi.GetPushConfigAsync(cancellationToken)).ToPushConfigNotificationsViewModel());

    /// <summary>Browserens abonnement (JSON fra js/push.js). 400 med beskeden, når api afviser det.</summary>
    [HttpPost]
    public async Task<IActionResult> RegisterDevice([FromBody] RegisterDeviceNotificationsViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return new JsonResult(NotificationsViewModelMapper.ToRegisterDeviceResultNotificationsViewModel(false, "Abonnementet mangler eller er ugyldigt."))
            {
                StatusCode = StatusCodes.Status400BadRequest
            };
        }

        var result = await assistantApi.RegisterPushDeviceAsync(model.ToRegisterPushDeviceRequestDto(), cancellationToken);
        if (result.Outcome == ApiOutcome.BadRequest)
        {
            return new JsonResult(NotificationsViewModelMapper.ToRegisterDeviceResultNotificationsViewModel(false,
                result.Errors.Values.SelectMany(x => x).FirstOrDefault() ?? "Abonnementet blev afvist."))
            {
                StatusCode = StatusCodes.Status400BadRequest
            };
        }

        Value(result);
        return Json(NotificationsViewModelMapper.ToRegisterDeviceResultNotificationsViewModel(true));
    }

    /// <summary>Browseren har slået push fra (JSON fra js/push.js). Et abonnement, api ikke kender, er også i orden.</summary>
    [HttpPost]
    public async Task<IActionResult> UnregisterDevice([FromBody] UnregisterDeviceNotificationsViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return new JsonResult(NotificationsViewModelMapper.ToUnregisterDeviceResultNotificationsViewModel(false)) { StatusCode = StatusCodes.Status400BadRequest };
        }

        var result = await assistantApi.UnregisterPushDeviceAsync(model.ToUnregisterPushDeviceRequestDto(), cancellationToken);
        if (result.Outcome != ApiOutcome.NotFound)
        {
            Value(result);
        }

        return Json(NotificationsViewModelMapper.ToUnregisterDeviceResultNotificationsViewModel(true));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteDevice(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.DeletePushDeviceAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            TempData[ErrorKey] = "Enheden findes ikke længere.";
        }
        else
        {
            Value(result);
            TempData[MessageKey] = "Enheden er fjernet og får ikke flere push.";
        }

        return RedirectToAction(nameof(Settings));
    }

    /// <summary>En push til alle brugerens enheder uden om indstillingerne.</summary>
    [HttpPost]
    public async Task<IActionResult> SendTest(CancellationToken cancellationToken)
    {
        var (message, error) = Value(await assistantApi.SendTestPushAsync(cancellationToken)).ToSendTestMessage();
        TempData[MessageKey] = message;
        TempData[ErrorKey] = error;
        return RedirectToAction(nameof(Settings));
    }

    private static T Value<T>(ApiResult<T> result) =>
        result.IsSuccess && result.Value is not null ? result.Value : throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");

    private static void Value(ApiResult result)
    {
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");
        }
    }
}
