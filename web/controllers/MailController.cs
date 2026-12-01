using Microsoft.AspNetCore.Mvc;
using web.Extensions;
using web.Infrastructure.Authentication;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.Mail;

namespace web.Controllers;

/// <summary>
/// Siden Mail (step 20): ejerens mails i assistentens postkasse (liste, søgning, læsning, sletning til papirkurven og vedhæftninger) og Del som mail af
/// referater og leverancer. Alt ligger i api (MailController), som også fører adgangsloggen.
/// </summary>
public class MailController(IAssistantApiService assistantApi) : Controller
{
    public const int PageSize = 25;
    private const string MessageKey = "Mail.Message";
    private const string ErrorKey = "Mail.Error";

    [HttpGet]
    public async Task<IActionResult> Index(string? q, int side = 1, CancellationToken cancellationToken = default)
    {
        var status = Value(await assistantApi.GetMailStatusAsync(cancellationToken));
        var page = Math.Max(1, side);
        var list = status.HasMailbox ? Value(await assistantApi.GetMailsAsync((page - 1) * PageSize, PageSize, q, cancellationToken)) : null;
        return View(status.ToIndexMailViewModel(list, q?.Trim(), page, PageSize, User.IsInRole(UserClaimTypes.AdminRole), DateTime.UtcNow,
            TempData[MessageKey] as string, TempData[ErrorKey] as string));
    }

    /// <summary>Et klik på en mail i listen: markeres som læst og åbnes (en GET ændrer aldrig noget, controllers.md regel 26).</summary>
    [HttpPost]
    public async Task<IActionResult> Open(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.MarkMailReadAsync(id, true, cancellationToken);
        return result.Outcome switch
        {
            ApiOutcome.Success => RedirectToAction(nameof(Read), new { id }),
            ApiOutcome.NotFound => NotFound(),
            ApiOutcome.Conflict => RedirectToAction(nameof(Index)),
            _ => throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}")
        };
    }

    [HttpGet]
    public async Task<IActionResult> Read(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.GetMailAsync(id, cancellationToken);
        return result.Outcome switch
        {
            ApiOutcome.Success => View(result.Value!.ToReadMailViewModel(TempData[MessageKey] as string, TempData[ErrorKey] as string)),
            ApiOutcome.NotFound => NotFound(),
            ApiOutcome.Conflict => RedirectToAction(nameof(Index)),
            _ => throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}")
        };
    }

    /// <summary>Flytter mailen til papirkurven på serveren. 409 (fx ingen papirkurv) vises på mailen.</summary>
    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.DeleteMailAsync(id, cancellationToken);
        switch (result.Outcome)
        {
            case ApiOutcome.Success:
                TempData[MessageKey] = "Mailen er flyttet til papirkurven i postkassen.";
                return RedirectToAction(nameof(Index));
            case ApiOutcome.NotFound:
                return NotFound();
            case ApiOutcome.Conflict:
            case ApiOutcome.Unavailable:
                TempData[ErrorKey] = result.Message ?? "Mailen kunne ikke slettes.";
                return RedirectToAction(nameof(Read), new { id });
            default:
                throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");
        }
    }

    /// <summary>Vedhæftningen hentes fra serveren og sendes altid som download, så den aldrig vises i appen (fx en HTML-fil).</summary>
    [HttpGet]
    public async Task<IActionResult> Attachment(Guid id, Guid attachmentId, CancellationToken cancellationToken)
    {
        var result = await assistantApi.OpenMailAttachmentAsync(id, attachmentId, cancellationToken);
        switch (result.Outcome)
        {
            case ApiOutcome.Success:
                return File(result.Value!.Content, "application/octet-stream", result.Value.FileName);
            case ApiOutcome.NotFound:
                return NotFound();
            case ApiOutcome.Conflict or ApiOutcome.BadRequest or ApiOutcome.Unavailable:
                TempData[ErrorKey] = result.Message ?? "Vedhæftningen kunne ikke hentes.";
                return RedirectToAction(nameof(Read), new { id });
            default:
                throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");
        }
    }

    [HttpPost]
    public async Task<IActionResult> SaveAttachment(Guid id, Guid attachmentId, CancellationToken cancellationToken)
    {
        var result = await assistantApi.SaveMailAttachmentAsync(id, new() { AttachmentId = attachmentId }, cancellationToken);
        switch (result.Outcome)
        {
            case ApiOutcome.Success:
                TempData[MessageKey] = $"Vedhæftningen er gemt som {result.Value!.Path}.";
                break;
            case ApiOutcome.NotFound:
                return NotFound();
            case ApiOutcome.Conflict or ApiOutcome.BadRequest or ApiOutcome.Unavailable:
                TempData[ErrorKey] = result.Message ?? result.Errors.Values.SelectMany(x => x).FirstOrDefault() ?? "Vedhæftningen kunne ikke gemmes.";
                break;
            default:
                throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");
        }

        return RedirectToAction(nameof(Read), new { id });
    }

    /// <summary>Del som mail: et referat (meetingId) eller en leverance (deliverableId).</summary>
    [HttpGet]
    public async Task<IActionResult> Share(Guid? meetingId, Guid? deliverableId, CancellationToken cancellationToken)
    {
        var model = await ShareModelAsync(meetingId, deliverableId, cancellationToken);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Share(ShareMailViewModel model, CancellationToken cancellationToken)
    {
        var fresh = await ShareModelAsync(model.MeetingId, model.DeliverableId, cancellationToken);
        if (fresh is null)
        {
            return NotFound();
        }

        var fileId = await ShareFileIdAsync(model.MeetingId, model.DeliverableId, cancellationToken);
        if (fileId is null)
        {
            ModelState.AddModelError(string.Empty, model.MeetingId is not null
                ? "Referatet er ikke gemt som fil endnu. Prøv igen om lidt."
                : "Leverancen har ingen fil endnu.");
        }

        if (ModelState.IsValid && fileId is not null)
        {
            var sent = await assistantApi.SendMailAsync(model.ToSendMailRequestDto(fileId.Value, User.FindFirst(UserClaimTypes.Email)?.Value), cancellationToken);
            if (sent.IsSuccess)
            {
                var message = $"Mailen er sendt til {string.Join(", ", sent.Value!.To.Concat(sent.Value.Cc))}.";
                TempData[model.MeetingId is not null || fresh.BackUrl.StartsWith("/Meetings/", StringComparison.Ordinal)
                    ? MeetingsController.MessageKey
                    : DeliverablesController.MessageKey] = message;
                return Redirect(fresh.BackUrl);
            }

            if (sent.Outcome is not (ApiOutcome.BadRequest or ApiOutcome.Conflict or ApiOutcome.NotFound or ApiOutcome.Unavailable))
            {
                throw new InvalidOperationException($"Uventet svar fra api: {sent.Outcome}. {sent.Message}");
            }

            if (sent.Errors.Count > 0)
            {
                ModelState.AddErrors(sent.Errors, [nameof(model.Subject), nameof(model.Body)]);
            }
            else
            {
                ModelState.AddModelError(string.Empty, sent.Message ?? "Mailen kunne ikke sendes.");
            }
        }

        // Visningsfelterne fyldes igen (controllers.md regel 33). Modtagerne og teksten beholdes.
        model.Heading = fresh.Heading;
        model.AttachmentName = fresh.AttachmentName;
        model.CanSend = fresh.CanSend;
        model.FromText = fresh.FromText;
        model.BackUrl = fresh.BackUrl;
        return View(model);
    }

    private async Task<ShareMailViewModel?> ShareModelAsync(Guid? meetingId, Guid? deliverableId, CancellationToken cancellationToken)
    {
        var status = Value(await assistantApi.GetMailStatusAsync(cancellationToken));
        var userName = User.FindFirst(UserClaimTypes.DisplayName)?.Value ?? User.Identity?.Name ?? string.Empty;
        if (meetingId is { } id)
        {
            var meeting = await assistantApi.GetMeetingAsync(id, cancellationToken);
            return meeting.IsSuccess ? meeting.Value!.ToShareReportViewModel(status, userName) : null;
        }

        if (deliverableId is not { } deliverableKey)
        {
            return null;
        }

        var deliverable = await assistantApi.GetDeliverableAsync(deliverableKey, cancellationToken);
        if (!deliverable.IsSuccess)
        {
            return null;
        }

        var source = deliverable.Value!.MeetingId is { } sourceMeeting ? await assistantApi.GetMeetingAsync(sourceMeeting, cancellationToken) : null;
        return deliverable.Value.ToShareDeliverableViewModel(source is { IsSuccess: true } ? source.Value : null, status, userName);
    }

    /// <summary>Filen, der vedhæftes: referatets Referat.md eller leverancens fil, slået op igen i api (aldrig fra formularen).</summary>
    private async Task<Guid?> ShareFileIdAsync(Guid? meetingId, Guid? deliverableId, CancellationToken cancellationToken)
    {
        if (meetingId is { } id)
        {
            var report = await assistantApi.GetMeetingReportAsync(id, cancellationToken);
            return report.IsSuccess ? report.Value!.ReportFileId : null;
        }

        if (deliverableId is { } deliverable)
        {
            var result = await assistantApi.GetDeliverableAsync(deliverable, cancellationToken);
            return result is { IsSuccess: true, Value.FileInTrash: false } ? result.Value.FileId : null;
        }

        return null;
    }

    private static T Value<T>(ApiResult<T> result) =>
        result.IsSuccess && result.Value is not null ? result.Value : throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");
}
