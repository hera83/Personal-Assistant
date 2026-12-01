using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using web.Extensions;
using web.Infrastructure.Authentication;
using web.Managers.Mailbox.Interfaces;
using web.Services.AssistantApi.Dtos.Common;
using web.ViewModels.Mailbox;

namespace web.Controllers;

/// <summary>
/// Indstillinger → Postkasse (step 20): assistentens postkasse med IMAP, SMTP, ejer og Systemets afsender. Kun administratorer. Alt ligger i api
/// (MailboxController), som også fører adgangsloggen. Adgangskoden sendes aldrig tilbage til browseren (connections.md regel 3).
/// </summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class MailboxController(IMailboxManager mailboxManager) : Controller
{
    private const string MessageKey = "Mailbox.Message";
    private const string ErrorKey = "Mailbox.Error";
    private const string FoldersKey = "Mailbox.Folders";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View((await mailboxManager.GetAsync(cancellationToken)).ToIndexMailboxViewModel(TempData[MessageKey] as string, TempData[ErrorKey] as string,
            TempData[FoldersKey] as string));

    [HttpPost]
    public async Task<IActionResult> Index(IndexMailboxViewModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var saved = await mailboxManager.SaveAsync(model.ToSaveMailboxRequestDto(), cancellationToken);
            if (saved.IsSuccess)
            {
                TempData[MessageKey] = "Postkassen er gemt. Klik på Test forbindelse for at se, om IMAP og SMTP virker.";
                return RedirectToAction(nameof(Index));
            }

            if (saved.Outcome != ApiOutcome.BadRequest)
            {
                throw new InvalidOperationException($"Uventet svar fra api: {saved.Outcome}. {saved.Message}");
            }

            ModelState.AddErrors(saved.Errors, [nameof(model.Address), nameof(model.SenderName), nameof(model.UserName), nameof(model.NewPassword),
                nameof(model.ImapHost), nameof(model.ImapPort), nameof(model.ImapSecurity), nameof(model.SmtpHost), nameof(model.SmtpPort),
                nameof(model.SmtpSecurity), nameof(model.TimeoutSeconds), nameof(model.InitialSyncDays), nameof(model.Folders)]);
        }

        model.PasswordMustBeRetyped = !string.IsNullOrEmpty(model.NewPassword);
        model.NewPassword = null;
        return View(model.WithOptions(await mailboxManager.GetAsync(cancellationToken)));
    }

    [HttpPost]
    public async Task<IActionResult> Test(CancellationToken cancellationToken)
    {
        var result = await mailboxManager.TestAsync(cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            TempData[ErrorKey] = "Gem postkassen, før forbindelsen kan testes.";
            return RedirectToAction(nameof(Index));
        }

        if (!result.IsSuccess || result.Value is not { } test)
        {
            throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");
        }

        var text = $"IMAP: {test.ImapMessage} SMTP: {test.SmtpMessage}";
        TempData[test.ImapOk && test.SmtpOk ? MessageKey : ErrorKey] = test.ImapOk && test.SmtpOk ? $"Forbindelsen virker. {text}" : $"Forbindelsen virker ikke helt. {text}";
        TempData[FoldersKey] = string.Join('\n', test.Folders);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(CancellationToken cancellationToken)
    {
        var result = await mailboxManager.DeleteAsync(cancellationToken);
        if (!result.IsSuccess && result.Outcome != ApiOutcome.NotFound)
        {
            throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");
        }

        TempData[MessageKey] = "Postkassen er fjernet, og de hentede mails er slettet i appen. Mailene på serveren er ikke rørt.";
        return RedirectToAction(nameof(Index));
    }
}
