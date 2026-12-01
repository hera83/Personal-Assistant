using Microsoft.AspNetCore.Mvc;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.Deliverables;

namespace web.Controllers;

/// <summary>
/// Leverancerne (step 16): siden Leverancer med alle projektplaner og POC-specifikationer, bestilling fra mødets side og en ny chance for
/// en, der fejlede. Dokumentet skrives af api i baggrunden og gemmes i dokumenterne, så siderne viser status, til det er færdigt.
/// </summary>
public class DeliverablesController(IAssistantApiService assistantApi) : Controller
{
    public const string MessageKey = "Deliverables.Message";
    public const string ErrorKey = "Deliverables.Error";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var deliverables = Value(await assistantApi.GetDeliverablesAsync(null, cancellationToken));
        return View(deliverables.ToIndexDeliverablesViewModel(TempData[MessageKey] as string, TempData[ErrorKey] as string));
    }

    /// <summary>Lav leverance fra mødets side. Svaret kommer tilbage på mødets side, hvor leverancen står med status.</summary>
    [HttpPost]
    public async Task<IActionResult> Create(CreateDeliverablesViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || model.Kind is not (DeliverablesViewModelMapper.ProjectPlan or DeliverablesViewModelMapper.PocSpecification))
        {
            TempData[MeetingsController.ErrorKey] = ModelState.Values.SelectMany(x => x.Errors).FirstOrDefault()?.ErrorMessage ?? "Vælg, hvad der skal laves.";
            return BackToMeeting(model.MeetingId);
        }

        var result = await assistantApi.CreateDeliverableAsync(model.ToCreateDeliverableRequestDto(), cancellationToken);
        switch (result.Outcome)
        {
            case ApiOutcome.Success:
                TempData[MeetingsController.MessageKey] = $"{result.Value!.KindName} bestilt. Den gemmes som {result.Value.Path}, når den er skrevet.";
                break;
            case ApiOutcome.NotFound:
                return NotFound();
            case ApiOutcome.BadRequest or ApiOutcome.Conflict:
                TempData[MeetingsController.ErrorKey] = result.Errors.Values.SelectMany(x => x).FirstOrDefault() ?? result.Message ?? "Leverancen kunne ikke bestilles.";
                break;
            default:
                Value(result);
                break;
        }

        return BackToMeeting(model.MeetingId);
    }

    /// <summary>En ny chance for en leverance, der fejlede, fra siden Leverancer eller mødets side (returnTo=meeting).</summary>
    [HttpPost]
    public async Task<IActionResult> Retry(Guid id, Guid? meetingId, CancellationToken cancellationToken)
    {
        var result = await assistantApi.RetryDeliverableAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var (messageKey, errorKey) = meetingId is null ? (MessageKey, ErrorKey) : (MeetingsController.MessageKey, MeetingsController.ErrorKey);
        if (result.Outcome == ApiOutcome.Conflict)
        {
            TempData[errorKey] = result.Message ?? "Leverancen kan ikke prøves igen.";
        }
        else
        {
            Value(result);
            TempData[messageKey] = "Leverancen laves igen.";
        }

        return meetingId is { } meeting ? BackToMeeting(meeting) : RedirectToAction(nameof(Index));
    }

    private RedirectToActionResult BackToMeeting(Guid meetingId) =>
        RedirectToAction(nameof(MeetingsController.Details), "Meetings", new { id = meetingId }, "leverancer");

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
