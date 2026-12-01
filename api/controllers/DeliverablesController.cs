using api.Dtos.Deliverables;
using api.Infrastructure.Authentication;
using api.Infrastructure.Logging;
using api.Managers.MeetingReports.Dtos;
using api.Managers.MeetingReports.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Leverancerne (step 16): projektplaner og POC-specifikationer ud fra et møde eller en samtale. En bestilling svarer 202 med det samme, og
/// dokumentet laves i baggrunden og gemmes som Markdown i dokumenterne. Bestillinger står i adgangsloggen.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.UserContext)]
public class DeliverablesController(IMeetingReportManager reportManager, ILogger<DeliverablesController> logger) : ControllerBase
{
    /// <summary>Brugerens leverancer, nyeste først, evt. kun et mødes.</summary>
    [HttpGet]
    public async Task<ActionResult<List<GetAllDeliverablesResponseDto>>> GetAll([FromQuery] GetAllDeliverablesRequestDto request,
        CancellationToken cancellationToken) =>
        Ok((await reportManager.GetDeliverablesAsync(UserContext.RequireUserId(User), request.MeetingId, cancellationToken))
            .Select(x => x.Fill(new GetAllDeliverablesResponseDto())).ToList());

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetByIdDeliverablesResponseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var deliverable = await reportManager.GetDeliverableAsync(UserContext.RequireUserId(User), id, cancellationToken);
        return deliverable is null ? NotFound() : Ok(deliverable.Fill(new GetByIdDeliverablesResponseDto()));
    }

    /// <summary>Bestiller en leverance. 202 med stien, filen får. 404 for et møde eller en samtale, der ikke findes, og 400 for en ugyldig mappe.</summary>
    [HttpPost]
    public async Task<ActionResult<CreateDeliverablesResponseDto>> Create(CreateDeliverablesRequestDto request, CancellationToken cancellationToken)
    {
        var result = await reportManager.CreateDeliverableAsync(UserContext.RequireUserId(User), request.ToNewDeliverableDto(), cancellationToken);
        switch (result.Outcome)
        {
            case DeliverableOutcome.Success:
                logger.LogAudit("CreateDeliverable", $"Deliverable:{result.Deliverable!.Id}", UserContext.Describe(User));
                var response = result.Deliverable.Fill(new CreateDeliverablesResponseDto());
                response.Path = result.Path ?? string.Empty;
                return AcceptedAtAction(nameof(GetById), new { id = response.Id }, response);
            case DeliverableOutcome.NotFound:
                return NotFound();
            case DeliverableOutcome.NotStopped:
                return Problem(detail: result.Error, statusCode: StatusCodes.Status409Conflict);
            default:
                ModelState.AddModelError(result.Outcome == DeliverableOutcome.InvalidFolder ? nameof(request.FolderPath) : string.Empty,
                    result.Error ?? "Ugyldig forespørgsel.");
                return ValidationProblem(ModelState);
        }
    }

    /// <summary>En fejlet leverance i kø igen. 409, når den ikke er fejlet.</summary>
    [HttpPost("{id:guid}")]
    public async Task<IActionResult> Retry(Guid id, CancellationToken cancellationToken)
    {
        var result = await reportManager.RetryDeliverableAsync(UserContext.RequireUserId(User), id, cancellationToken);
        return result.Outcome switch
        {
            DeliverableOutcome.Success => NoContent(),
            DeliverableOutcome.NotFound => NotFound(),
            _ => Problem(detail: result.Error, statusCode: StatusCodes.Status409Conflict)
        };
    }
}
