using api.Dtos.Mailbox;
using api.Infrastructure.Authentication;
using api.Infrastructure.Logging;
using api.Managers.Connections.Interfaces;
using api.Managers.Mail.Dtos;
using api.Managers.Mail.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Assistentens postkasse (Indstillinger → Postkasse i web, step 20 og connections.md). Kun administratorer. Ændringer og tests står i adgangsloggen
/// (connections.md regel 8). Hybrid-reglen: opsætningen går til managers/Mail/ og Test forbindelse til managers/Connections/.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.AdminUser)]
public class MailboxController(
    IMailManager mailManager,
    IConnectionsManager connectionsManager,
    ILogger<MailboxController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<GetMailboxResponseDto>> Get(CancellationToken cancellationToken) =>
        Ok((await mailManager.GetMailboxAsync(cancellationToken)).ToGetMailboxResponseDto());

    [HttpPut]
    public async Task<ActionResult<SaveMailboxResponseDto>> Save(SaveMailboxRequestDto request, CancellationToken cancellationToken)
    {
        var result = await mailManager.SaveMailboxAsync(request.ToMailboxSettingsDto(), cancellationToken);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(result.Field ?? string.Empty, result.Error ?? "Ugyldig forespørgsel.");
            return ValidationProblem(ModelState);
        }

        logger.LogAudit("UpdateMailbox", $"Mailbox:{result.Value!.Id}", UserContext.Describe(User));
        return Ok(result.Value.ToSaveMailboxResponseDto());
    }

    /// <summary>Sletter postkassen og de hentede mails i appen. Mails på serveren røres ikke.</summary>
    [HttpDelete]
    public async Task<IActionResult> Delete(CancellationToken cancellationToken)
    {
        if (!await mailManager.DeleteMailboxAsync(cancellationToken))
        {
            return NotFound();
        }

        logger.LogAudit("DeleteMailbox", "Mailbox:-", UserContext.Describe(User));
        return NoContent();
    }

    /// <summary>Test forbindelse: IMAP og SMTP hver for sig. Svarer 200 med resultatet, også når serveren ikke svarer.</summary>
    [HttpPost]
    public async Task<ActionResult<TestMailboxResponseDto>> Test(CancellationToken cancellationToken)
    {
        var result = await connectionsManager.TestMailboxAsync(cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        logger.LogAudit("TestMailbox", "Mailbox:-", UserContext.Describe(User));
        return Ok(result.ToTestMailboxResponseDto());
    }
}
