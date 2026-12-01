using System.Text;
using Microsoft.AspNetCore.Mvc;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.MeetingReports;
using web.Services.AssistantApi.Dtos.Meetings;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.MeetingReports;

namespace web.Controllers;

/// <summary>
/// Mødereferatet (step 16): ret resumé, punkter og opgaver, godkend, Lav referatet igen, Transskribér igen, svaret på Spørg, eksport som
/// Markdown og den printvenlige side. id er altid mødets id, og alt vender tilbage til mødets side (Post/Redirect/Get) med beskeden der.
/// State giver referatets tilstand som JSON til js/meeting-details.js, som genindlæser siden, når et referat eller en leverance er færdig.
/// </summary>
public class MeetingReportsController(IAssistantApiService assistantApi) : Controller
{
    [HttpGet]
    public async Task<IActionResult> EditSummary(Guid id, CancellationToken cancellationToken)
    {
        var (meeting, report) = await LoadAsync(id, cancellationToken);
        return meeting is null || report is null ? NotFound() : View(report.ToEditSummaryMeetingReportsViewModel(meeting));
    }

    [HttpPost]
    public async Task<IActionResult> EditSummary(Guid id, EditSummaryMeetingReportsViewModel model, CancellationToken cancellationToken)
    {
        model.MeetingId = id;
        if (ModelState.IsValid)
        {
            var result = await assistantApi.UpdateMeetingReportSummaryAsync(id, model.ToUpdateReportSummaryRequestDto(), cancellationToken);
            if (Saved(result, "Referatet er rettet.", nameof(model.Summary)) is { } done)
            {
                return done;
            }
        }

        var (meeting, _) = await LoadAsync(id, cancellationToken);
        if (meeting is null)
        {
            return NotFound();
        }

        model.MeetingTitle = meeting.Title;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> EditItems(Guid id, string kind, CancellationToken cancellationToken)
    {
        var (meeting, report) = await LoadAsync(id, cancellationToken);
        return meeting is null || report is null || !IsKind(kind) ? NotFound() : View(report.ToEditItemsMeetingReportsViewModel(meeting, kind));
    }

    [HttpPost]
    public async Task<IActionResult> EditItems(Guid id, EditItemsMeetingReportsViewModel model, CancellationToken cancellationToken)
    {
        model.MeetingId = id;
        if (!IsKind(model.Kind))
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var result = await assistantApi.UpdateMeetingReportItemsAsync(id, model.ToUpdateReportItemsRequestDto(), cancellationToken);
            if (Saved(result, model.Kind == MeetingReportsViewModelMapper.Decision ? "Beslutningerne er rettet." : "De åbne spørgsmål er rettet.",
                    string.Empty) is { } done)
            {
                return done;
            }
        }

        var (meeting, report) = await LoadAsync(id, cancellationToken);
        if (meeting is null || report is null)
        {
            return NotFound();
        }

        model.MeetingTitle = meeting.Title;
        return View(model.Refill(report.AssistantName));
    }

    [HttpGet]
    public async Task<IActionResult> AddTask(Guid id, CancellationToken cancellationToken)
    {
        var (meeting, report) = await LoadAsync(id, cancellationToken);
        return meeting is null ? NotFound() : View(meeting.ToAddTaskMeetingReportsViewModel(report?.AssistantName ?? string.Empty));
    }

    [HttpPost]
    public async Task<IActionResult> AddTask(Guid id, AddTaskMeetingReportsViewModel model, CancellationToken cancellationToken)
    {
        model.MeetingId = id;
        if (ModelState.IsValid)
        {
            var result = await assistantApi.AddMeetingReportTaskAsync(id, model.ToReportTaskRequestDto(), cancellationToken);
            if (Saved(result, "Opgaven er tilføjet.", nameof(model.Title), "opgaver") is { } done)
            {
                return done;
            }
        }

        var (meeting, report) = await LoadAsync(id, cancellationToken);
        return meeting is null ? NotFound() : View(model.Refill(meeting, report?.AssistantName ?? string.Empty));
    }

    [HttpGet]
    public async Task<IActionResult> EditTask(Guid id, Guid taskId, CancellationToken cancellationToken)
    {
        var (meeting, report) = await LoadAsync(id, cancellationToken);
        var task = report?.Tasks.FirstOrDefault(x => x.Id == taskId);
        return meeting is null || task is null ? NotFound() : View(task.ToEditTaskMeetingReportsViewModel(meeting, report!.AssistantName));
    }

    [HttpPost]
    public async Task<IActionResult> EditTask(Guid id, EditTaskMeetingReportsViewModel model, CancellationToken cancellationToken)
    {
        model.MeetingId = id;
        if (ModelState.IsValid)
        {
            var result = await assistantApi.UpdateMeetingReportTaskAsync(model.TaskId, model.ToReportTaskRequestDto(), cancellationToken);
            if (Saved(result, "Opgaven er rettet.", nameof(model.Title), "opgaver") is { } done)
            {
                return done;
            }
        }

        var (meeting, report) = await LoadAsync(id, cancellationToken);
        return meeting is null ? NotFound() : View(model.Refill(meeting, report?.AssistantName ?? string.Empty));
    }

    /// <summary>Afkrydsning af en opgave (en knap pr. opgave).</summary>
    [HttpPost]
    public async Task<IActionResult> SetTaskDone(Guid id, Guid taskId, bool done, CancellationToken cancellationToken)
    {
        var result = await assistantApi.SetMeetingReportTaskDoneAsync(taskId, MeetingReportsViewModelMapper.ToSetReportTaskDoneRequestDto(done), cancellationToken);
        return Done(result, null, "opgaver");
    }

    [HttpPost]
    public async Task<IActionResult> DeleteTask(Guid id, Guid taskId, CancellationToken cancellationToken) =>
        Done(await assistantApi.DeleteMeetingReportTaskAsync(taskId, cancellationToken), "Opgaven er slettet.", "opgaver");

    [HttpPost]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken) =>
        Done(await assistantApi.ApproveMeetingReportAsync(id, cancellationToken), "Referatet er godkendt.");

    [HttpPost]
    public async Task<IActionResult> Regenerate(Guid id, CancellationToken cancellationToken) =>
        Done(await assistantApi.RegenerateMeetingReportAsync(id, cancellationToken), "Referatet laves igen. Det tager typisk et par minutter.");

    [HttpPost]
    public async Task<IActionResult> Retranscribe(Guid id, CancellationToken cancellationToken) =>
        Done(await assistantApi.RetranscribeMeetingAsync(id, cancellationToken),
            "Mødet transskriberes igen. Bagefter kan du lave referatet igen ud fra den nye transskription.");

    /// <summary>Svaret på Transskribér igen: Spørg.</summary>
    [HttpPost]
    public async Task<IActionResult> Decide(Guid id, bool retranscribe, CancellationToken cancellationToken) =>
        Done(await assistantApi.DecideMeetingReportAsync(id, MeetingReportsViewModelMapper.ToDecideReportRequestDto(retranscribe), cancellationToken),
            retranscribe ? "Mødet transskriberes igen, og så laves referatet." : "Referatet laves nu.");

    /// <summary>Referatet som Markdown-fil.</summary>
    [HttpGet]
    public async Task<IActionResult> Export(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.ExportMeetingReportAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var export = Value(result);
        return File(Encoding.UTF8.GetBytes(export.Markdown), "text/markdown; charset=utf-8", export.FileName);
    }

    /// <summary>Referatet som Word-dokument (step 25), lavet af api ud fra samme Markdown. Streames fra api.</summary>
    [HttpGet]
    public async Task<IActionResult> ExportDocx(Guid id, CancellationToken cancellationToken)
    {
        var download = await assistantApi.OpenMeetingReportDocxAsync(id, cancellationToken);
        if (download.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var value = Value(download);
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(value.Content, value.ContentType, value.FileName);
    }

    /// <summary>Den printvenlige side, som browseren kan udskrive eller gemme som PDF.</summary>
    [HttpGet]
    public async Task<IActionResult> Print(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.ExportMeetingReportAsync(id, cancellationToken);
        var meeting = await assistantApi.GetMeetingAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound || meeting.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        return View(Value(result).ToPrintMeetingReportsViewModel(id, Value(meeting).Title));
    }

    /// <summary>Tilstanden som JSON til js/meeting-details.js.</summary>
    [HttpGet]
    public async Task<IActionResult> State(Guid id, CancellationToken cancellationToken)
    {
        var report = await assistantApi.GetMeetingReportAsync(id, cancellationToken);
        if (report.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var deliverables = await assistantApi.GetDeliverablesAsync(id, cancellationToken);
        return Json(Value(report).ToStateMeetingReportsViewModel(Value(deliverables)));
    }

    private async Task<(MeetingDto? Meeting, MeetingReportDto? Report)> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var meeting = await assistantApi.GetMeetingAsync(id, cancellationToken);
        if (meeting.Outcome == ApiOutcome.NotFound)
        {
            return (null, null);
        }

        var report = await assistantApi.GetMeetingReportAsync(id, cancellationToken);
        return (Value(meeting), report.IsSuccess && report.Value?.Status != "None" ? report.Value : null);
    }

    /// <summary>
    /// Gemt: tilbage til mødets side med beskeden. 400 giver fejlene i formularen (null, så formularen vises igen), og 409 (referatet laves)
    /// en fejl i formularen. 404 er "findes ikke".
    /// </summary>
    private IActionResult? Saved(ApiResult result, string message, string field, string? fragment = null)
    {
        switch (result.Outcome)
        {
            case ApiOutcome.Success:
                TempData[MeetingsController.MessageKey] = message;
                return BackToMeeting(fragment);
            case ApiOutcome.NotFound:
                return NotFound();
            case ApiOutcome.BadRequest:
                ModelState.AddErrors(result.Errors, [field]);
                return null;
            case ApiOutcome.Conflict:
                ModelState.AddModelError(string.Empty, result.Message ?? "Referatet kan ikke rettes lige nu.");
                return null;
            default:
                Value(result);
                return null;
        }
    }

    /// <summary>En handling uden formular: tilbage til mødets side med beskeden, eller fejlen fra api (409) som fejl på siden.</summary>
    private IActionResult Done(ApiResult result, string? message, string? fragment = null)
    {
        switch (result.Outcome)
        {
            case ApiOutcome.NotFound:
                return NotFound();
            case ApiOutcome.Conflict or ApiOutcome.BadRequest:
                TempData[MeetingsController.ErrorKey] = result.Message ?? "Det kan ikke lade sig gøre lige nu.";
                break;
            default:
                Value(result);
                if (message is not null)
                {
                    TempData[MeetingsController.MessageKey] = message;
                }

                break;
        }

        return BackToMeeting(fragment);
    }

    private RedirectToActionResult BackToMeeting(string? fragment) =>
        RedirectToAction(nameof(MeetingsController.Details), "Meetings", new { id = RouteData.Values["id"] }, fragment ?? "referat");

    private static bool IsKind(string? kind) => kind is MeetingReportsViewModelMapper.Decision or MeetingReportsViewModelMapper.OpenQuestion;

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
