using api.Dtos.Mail;
using api.Infrastructure.Authentication;
using api.Managers.Mail.Dtos;
using api.Managers.Mail.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Mails i assistentens postkasse (siden Mail i web, step 20): kun for postkassens ejer. Afsendelse (Del) også for brugere uden egen postkasse fra
/// Systemets afsender. Sendte og slettede mails står i adgangsloggen med id'er (managers/Mail/). Uden postkasse svares 409.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.UserContext)]
public class MailController(IMailManager mailManager) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<GetStatusMailResponseDto>> GetStatus(CancellationToken cancellationToken) =>
        Ok((await mailManager.GetStatusAsync(UserContext.RequireUserId(User), cancellationToken)).ToGetStatusMailResponseDto());

    [HttpGet]
    public async Task<ActionResult<GetAllMailResponseDto>> GetAll([FromQuery] GetAllMailRequestDto request, CancellationToken cancellationToken)
    {
        var userId = UserContext.RequireUserId(User);
        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var hits = await mailManager.SearchAsync(userId, request.Query, request.Take, cancellationToken);
            return hits.IsSuccess ? Ok(hits.Value!.ToGetAllMailResponseDto()) : Failure(hits);
        }

        var page = await mailManager.GetPageAsync(userId, request.Skip, request.Take, request.UnreadOnly, request.SinceUtc, cancellationToken);
        return page.IsSuccess ? Ok(page.Value!.ToGetAllMailResponseDto()) : Failure(page);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetByIdMailResponseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await mailManager.GetAsync(UserContext.RequireUserId(User), id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value!.ToGetByIdMailResponseDto()) : Failure(result);
    }

    [HttpPost("{id:guid}")]
    public async Task<IActionResult> MarkRead(Guid id, MarkReadMailRequestDto request, CancellationToken cancellationToken)
    {
        var result = await mailManager.SetReadAsync(UserContext.RequireUserId(User), id, request.IsRead, cancellationToken);
        return result.IsSuccess ? NoContent() : Failure(result);
    }

    /// <summary>Flytter mailen til papirkurven på serveren og fjerner den i appen. 409, når serveren ingen papirkurv har.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await mailManager.DeleteAsync(UserContext.RequireUserId(User), id, cancellationToken);
        return result.IsSuccess ? NoContent() : Failure(result);
    }

    /// <summary>Henter vedhæftningen fra serveren. Sendes altid som download (application/octet-stream), så den aldrig vises i appen.</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> DownloadAttachment(Guid id, [FromQuery] DownloadAttachmentMailRequestDto request, CancellationToken cancellationToken)
    {
        var result = await mailManager.DownloadAttachmentAsync(UserContext.RequireUserId(User), id, request.AttachmentId, cancellationToken);
        if (!result.IsSuccess)
        {
            return Failure(result);
        }

        var file = result.Value!;
        return File(file.Content, "application/octet-stream", file.FileName);
    }

    [HttpPost("{id:guid}")]
    public async Task<ActionResult<SaveAttachmentMailResponseDto>> SaveAttachment(Guid id, SaveAttachmentMailRequestDto request, CancellationToken cancellationToken)
    {
        var result = await mailManager.SaveAttachmentAsync(UserContext.RequireUserId(User), id, request.AttachmentId, request.Folder, cancellationToken);
        return result.IsSuccess ? Ok(result.Value!.ToSaveAttachmentMailResponseDto()) : Failure(result);
    }

    [HttpPost]
    public async Task<ActionResult<SendMailResponseDto>> Send(SendMailRequestDto request, CancellationToken cancellationToken)
    {
        var result = await mailManager.SendAsync(UserContext.RequireUserId(User), request.ToSendMailDto(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value!.ToSendMailResponseDto()) : Failure(result);
    }

    private ActionResult Failure<T>(MailResultDto<T> result)
    {
        switch (result.Outcome)
        {
            case MailOutcome.NotFound when result.Field is null:
                return Problem(detail: result.Error, statusCode: StatusCodes.Status404NotFound);
            case MailOutcome.NoMailbox or MailOutcome.Conflict:
                return Problem(detail: result.Error, statusCode: StatusCodes.Status409Conflict);
            default:
                ModelState.AddModelError(result.Field ?? string.Empty, result.Error ?? "Ugyldig forespørgsel.");
                return ValidationProblem(ModelState);
        }
    }
}
