using api.Data.Models;
using api.Dtos.MeetingReports;
using api.Extensions;
using api.Infrastructure.Authentication;
using api.Infrastructure.Logging;
using api.Managers.MeetingReports.Dtos;
using api.Managers.MeetingReports.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Mødereferaterne (step 16): referatet med opgaverne, rettelser, godkendelse, Lav referatet igen, Transskribér igen, svaret på Spørg,
/// opgaverne og eksporten. Rettelser svarer 204, og brugeren henter referatet igen. 409, mens referatet eller transskriptionen laves.
/// Eksporten, Transskribér igen og Lav referatet igen står i adgangsloggen.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.UserContext)]
public class MeetingReportsController(IMeetingReportManager reportManager, ILogger<MeetingReportsController> logger) : ControllerBase
{
    /// <summary>Referatet. Er mødet stoppet uden referat, oprettes det efter brugerens valg af Transskribér igen.</summary>
    [HttpGet("{meetingId:guid}")]
    public async Task<ActionResult<GetMeetingReportsResponseDto>> Get(Guid meetingId, CancellationToken cancellationToken)
    {
        var view = await reportManager.GetAsync(UserContext.RequireUserId(User), meetingId, cancellationToken);
        return view is null ? NotFound() : Ok(view.ToGetMeetingReportsResponseDto());
    }

    /// <summary>Resuméet og hovedpunkterne.</summary>
    [HttpPut("{meetingId:guid}")]
    public async Task<IActionResult> UpdateSummary(Guid meetingId, UpdateSummaryMeetingReportsRequestDto request, CancellationToken cancellationToken) =>
        Result(await reportManager.UpdateSummaryAsync(UserContext.RequireUserId(User), meetingId, request.Summary, request.KeyPoints, cancellationToken),
            nameof(request.Summary));

    /// <summary>Alle beslutninger eller alle åbne spørgsmål. Besluttet og foreslået følger punkterne.</summary>
    [HttpPut("{meetingId:guid}")]
    public async Task<IActionResult> UpdateItems(Guid meetingId, UpdateItemsMeetingReportsRequestDto request, CancellationToken cancellationToken) =>
        Result(await reportManager.UpdateItemsAsync(UserContext.RequireUserId(User), meetingId, request.ToKind(), request.ToEditReportItemDtos(),
            cancellationToken), nameof(request.Items));

    /// <summary>Referatet er gennemset og ikke længere et udkast.</summary>
    [HttpPost("{meetingId:guid}")]
    public async Task<IActionResult> Approve(Guid meetingId, CancellationToken cancellationToken) =>
        Result(await reportManager.ApproveAsync(UserContext.RequireUserId(User), meetingId, cancellationToken));

    /// <summary>Lav referatet igen. Opgaver, brugeren selv har tilføjet, bliver.</summary>
    [HttpPost("{meetingId:guid}")]
    public async Task<IActionResult> Regenerate(Guid meetingId, CancellationToken cancellationToken)
    {
        var result = await reportManager.RegenerateAsync(UserContext.RequireUserId(User), meetingId, cancellationToken);
        if (result.Outcome == MeetingReportOutcome.Success)
        {
            logger.LogAudit("RegenerateMeetingReport", $"Meeting:{meetingId}", UserContext.Describe(User));
        }

        return Result(result);
    }

    /// <summary>Skriv mødets lyd ned igen med rollen Transskription. 409 uden lyd, uden model eller mens det sker.</summary>
    [HttpPost("{meetingId:guid}")]
    public async Task<IActionResult> Retranscribe(Guid meetingId, CancellationToken cancellationToken)
    {
        var result = await reportManager.RetranscribeAsync(UserContext.RequireUserId(User), meetingId, cancellationToken);
        if (result.Outcome == MeetingReportOutcome.Success)
        {
            logger.LogAudit("RetranscribeMeeting", $"Meeting:{meetingId}", UserContext.Describe(User));
        }

        return Result(result);
    }

    /// <summary>Svaret på Transskribér igen: Spørg.</summary>
    [HttpPost("{meetingId:guid}")]
    public async Task<IActionResult> Decide(Guid meetingId, DecideMeetingReportsRequestDto request, CancellationToken cancellationToken) =>
        Result(await reportManager.DecideAsync(UserContext.RequireUserId(User), meetingId, request.Retranscribe, cancellationToken));

    [HttpPost("{meetingId:guid}")]
    public async Task<ActionResult<AddTaskMeetingReportsResponseDto>> AddTask(Guid meetingId, AddTaskMeetingReportsRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await reportManager.AddTaskAsync(UserContext.RequireUserId(User), meetingId, request.ToEditTaskDto(), cancellationToken);
        return result.Task is { } task
            ? CreatedAtAction(nameof(Get), new { meetingId }, task.Fill(new AddTaskMeetingReportsResponseDto()))
            : Rejected(result.Outcome, result.Error, nameof(request.Title));
    }

    [HttpPut("{taskId:guid}")]
    public async Task<IActionResult> UpdateTask(Guid taskId, UpdateTaskMeetingReportsRequestDto request, CancellationToken cancellationToken)
    {
        var result = await reportManager.UpdateTaskAsync(UserContext.RequireUserId(User), taskId, request.ToEditTaskDto(), cancellationToken);
        return result.Task is null ? Rejected(result.Outcome, result.Error, nameof(request.Title)) : NoContent();
    }

    /// <summary>Afkrydsning af en opgave.</summary>
    [HttpPost("{taskId:guid}")]
    public async Task<IActionResult> SetTaskDone(Guid taskId, SetTaskDoneMeetingReportsRequestDto request, CancellationToken cancellationToken)
    {
        var result = await reportManager.SetTaskDoneAsync(UserContext.RequireUserId(User), taskId, request.Done, cancellationToken);
        return result.Task is null ? NotFound() : NoContent();
    }

    [HttpDelete("{taskId:guid}")]
    public async Task<IActionResult> DeleteTask(Guid taskId, CancellationToken cancellationToken) =>
        await reportManager.DeleteTaskAsync(UserContext.RequireUserId(User), taskId, cancellationToken) ? NoContent() : NotFound();

    /// <summary>Referatet som Markdown til download og den printvenlige side. 404 uden et færdigt referat.</summary>
    [HttpGet("{meetingId:guid}")]
    public async Task<ActionResult<ExportMeetingReportsResponseDto>> Export(Guid meetingId, CancellationToken cancellationToken)
    {
        var export = await reportManager.ExportAsync(UserContext.RequireUserId(User), meetingId, cancellationToken);
        if (export is null)
        {
            return NotFound();
        }

        logger.LogAudit("ExportMeetingReport", $"Meeting:{meetingId}", UserContext.Describe(User));
        return Ok(export.ToExportMeetingReportsResponseDto());
    }

    /// <summary>Referatet som Word-dokument (step 25), samme indhold som Export. 404 uden et færdigt referat.</summary>
    [HttpGet("{meetingId:guid}")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, MarkdownDocxWriter.ContentType)]
    public async Task<IActionResult> ExportDocx(Guid meetingId, CancellationToken cancellationToken)
    {
        var export = await reportManager.ExportDocxAsync(UserContext.RequireUserId(User), meetingId, cancellationToken);
        if (export is null)
        {
            return NotFound();
        }

        logger.LogAudit("ExportMeetingReport", $"Meeting:{meetingId}", UserContext.Describe(User));
        return File(export.Content, MarkdownDocxWriter.ContentType, export.FileName);
    }

    /// <summary>Forslagene under mødet (beslutninger og opgaver) med status, i den rækkefølge, de blev sagt (step 17).</summary>
    [HttpGet("{meetingId:guid}")]
    public async Task<ActionResult<List<GetSuggestionsMeetingReportsResponseDto>>> GetSuggestions(Guid meetingId, CancellationToken cancellationToken)
    {
        var suggestions = await reportManager.GetSuggestionsAsync(UserContext.RequireUserId(User), meetingId, cancellationToken);
        return suggestions is null ? NotFound() : Ok(suggestions.Select(x => x.ToGetSuggestionsMeetingReportsResponseDto()).ToList());
    }

    /// <summary>Bekræfter et forslag under mødet, evt. med brugerens rettelse. Det bliver besluttet og står i referatet. 409, når mødet er stoppet.</summary>
    [HttpPost("{id:guid}")]
    public async Task<ActionResult<ConfirmSuggestionMeetingReportsResponseDto>> ConfirmSuggestion(Guid id, ConfirmSuggestionMeetingReportsRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await reportManager.UpdateSuggestionAsync(UserContext.RequireUserId(User), id, LiveSuggestionStatus.Confirmed, request.ToEditSuggestionDto(),
            cancellationToken);
        return result.Suggestion is null ? Rejected(result.Outcome, result.Error, nameof(request.Text)) : Ok(result.Suggestion.ToConfirmSuggestionMeetingReportsResponseDto());
    }

    /// <summary>Afviser et forslag under mødet: det kommer ikke med i referatet, heller ikke når det laves igen. 409, når mødet er stoppet.</summary>
    [HttpPost("{id:guid}")]
    public async Task<IActionResult> RejectSuggestion(Guid id, CancellationToken cancellationToken)
    {
        var result = await reportManager.UpdateSuggestionAsync(UserContext.RequireUserId(User), id, LiveSuggestionStatus.Rejected, null, cancellationToken);
        return result.Suggestion is null ? Rejected(result.Outcome, result.Error, string.Empty) : NoContent();
    }

    private IActionResult Result(MeetingReportResultDto result, string field = "") =>
        result.Outcome == MeetingReportOutcome.Success ? NoContent() : Rejected(result.Outcome, result.Error, field);

    private ActionResult Rejected(MeetingReportOutcome outcome, string? error, string field)
    {
        switch (outcome)
        {
            case MeetingReportOutcome.NotFound:
                return NotFound();
            case MeetingReportOutcome.Invalid:
                ModelState.AddModelError(field, error ?? "Ugyldig forespørgsel.");
                return ValidationProblem(ModelState);
            default:
                return Problem(detail: error, statusCode: StatusCodes.Status409Conflict);
        }
    }
}
