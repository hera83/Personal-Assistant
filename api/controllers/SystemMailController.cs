using api.Dtos.SystemMail;
using api.Infrastructure.Authentication;
using api.Managers.Mail.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Systemets mails (step 20), fx linket til Glemt adgangskode? fra web. Kræver den betroede klient (en nøgle med Må handle på vegne af brugere) og
/// ingen bruger-kontekst, fordi brugeren ikke er logget ind. Sendes fra Systemets afsender og står i adgangsloggen uden modtager og indhold.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.TrustedClient)]
public class SystemMailController(IMailManager mailManager) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<GetStatusSystemMailResponseDto>> GetStatus(CancellationToken cancellationToken) =>
        Ok(SystemMailMapper.ToGetStatusSystemMailResponseDto(await mailManager.IsSystemSenderAvailableAsync(cancellationToken)));

    /// <summary>204, når mailen er sendt. 409 uden Systemets afsender og 400 for en ugyldig modtager.</summary>
    [HttpPost]
    public async Task<IActionResult> Send(SendSystemMailRequestDto request, CancellationToken cancellationToken)
    {
        var result = await mailManager.SendSystemAsync(request.ToSystemMailDto(), cancellationToken);
        if (result.IsSuccess)
        {
            // managers/Mail/ skriver SendSystemMail med mailens id i adgangsloggen.
            return NoContent();
        }

        if (result.Outcome == Managers.Mail.Dtos.MailOutcome.NoMailbox)
        {
            return Problem(detail: result.Error, statusCode: StatusCodes.Status409Conflict);
        }

        ModelState.AddModelError(result.Field ?? string.Empty, result.Error ?? "Ugyldig forespørgsel.");
        return ValidationProblem(ModelState);
    }
}
