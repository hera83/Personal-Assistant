using web.Infrastructure.Authentication;
using web.Infrastructure.Logging;
using web.Infrastructure.Security;
using web.Managers.Users.Dtos;
using web.Managers.Users.Interfaces;
using web.Repositories.Users.Interfaces;
using web.ViewModels.Account;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace web.Controllers;

public class AccountController(
    IUserRepository userRepository,
    IUserManager userManager,
    PasswordResetQueue passwordResetQueue,
    ILogger<AccountController> logger) : Controller
{
    private const string LoginMessageKey = "Account.LoginMessage";
    private const string ResetSentKey = "Account.ResetSent";
    private const string ResetTokenKey = "Account.ResetToken";

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null) => View(new LoginAccountViewModel
    {
        ReturnUrl = returnUrl,
        ForgotPasswordAvailable = userManager.IsPasswordResetConfigured(),
        Message = TempData[LoginMessageKey] as string
    });

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<IActionResult> Login(LoginAccountViewModel model, CancellationToken cancellationToken)
    {
        model.ForgotPasswordAvailable = userManager.IsPasswordResetConfigured();
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userRepository.ValidateCredentialsAsync(model.UserName, model.Password, cancellationToken);
        if (user is null)
        {
            // Uden brugernavn: det kan være en adgangskode, der er skrevet i feltet ved en fejl (logging.md regel 5).
            logger.LogAudit("LoginFailed", "User:-", "-");
            ModelState.AddModelError(string.Empty, "Forkert brugernavn eller adgangskode.");
            return View(model);
        }

        logger.LogAudit("Login", $"User:{user.Id}", user.Id.ToString());
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, UserPrincipalFactory.Create(user),
            new AuthenticationProperties { IsPersistent = model.RememberMe });

        return Url.IsLocalUrl(model.ReturnUrl) ? LocalRedirect(model.ReturnUrl) : RedirectToAction(nameof(HomeController.Index), "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        var userId = UserPrincipalFactory.GetUserId(User)?.ToString() ?? "-";
        logger.LogAudit("Logout", $"User:{userId}", userId);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    /// <summary>Glemt adgangskode? (step 20). Siden siger, når der ikke kan sendes mails (ingen Systemets afsender).</summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(CancellationToken cancellationToken) => View(new ForgotPasswordAccountViewModel
    {
        Available = await userManager.CanSendPasswordResetAsync(cancellationToken),
        Sent = TempData[ResetSentKey] is true
    });

    /// <summary>
    /// Lægger kun e-mailen i køen og svarer med samme besked, uanset om den hører til en bruger, så hverken svaret eller tiden afslører det.
    /// Begrænset som login (RateLimitPolicies.Login).
    /// </summary>
    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordAccountViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            model.Available = await userManager.CanSendPasswordResetAsync(cancellationToken);
            return View(model);
        }

        passwordResetQueue.Enqueue(model.Email.Trim());
        TempData[ResetSentKey] = true;
        return RedirectToAction(nameof(ForgotPassword));
    }

    /// <summary>
    /// Linket fra mailen. Tokenet flyttes fra adressen til TempData (krypteret med Data Protection), og siden vises uden tokenet i adressen, så det
    /// ikke bliver i browserens historik eller sendes videre.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword(string? token, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(token))
        {
            TempData[ResetTokenKey] = token;
            return RedirectToAction(nameof(ResetPassword));
        }

        var stored = TempData.Peek(ResetTokenKey) as string;
        return View(new ResetPasswordAccountViewModel { Valid = await userManager.IsPasswordResetValidAsync(stored, cancellationToken) });
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<IActionResult> ResetPassword(ResetPasswordAccountViewModel model, CancellationToken cancellationToken)
    {
        var token = TempData.Peek(ResetTokenKey) as string;
        if (!ModelState.IsValid)
        {
            model.Valid = await userManager.IsPasswordResetValidAsync(token, cancellationToken);
            return View(model);
        }

        if (await userManager.ResetPasswordAsync(token, model.NewPassword, cancellationToken) != ResetPasswordResult.Success)
        {
            TempData.Remove(ResetTokenKey);
            return View(new ResetPasswordAccountViewModel { Valid = false });
        }

        TempData.Remove(ResetTokenKey);
        TempData[LoginMessageKey] = "Din adgangskode er ændret. Log ind med den nye.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordAccountViewModel());

    [HttpPost]
    public async Task<IActionResult> ChangePassword(ChangePasswordAccountViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var userId = UserPrincipalFactory.GetUserId(User);
        var user = userId is null ? null : await userRepository.ChangePasswordAsync(userId.Value, model.CurrentPassword, model.NewPassword, cancellationToken);
        if (user is null)
        {
            ModelState.AddModelError(nameof(model.CurrentPassword), "Den nuværende adgangskode er forkert.");
            return View(model);
        }

        logger.LogAudit("ChangePassword", $"User:{user.Id}", user.Id.ToString());

        // Ny security stamp: log ind igen, så cookien stadig er gyldig.
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, UserPrincipalFactory.Create(user));
        return RedirectToAction(nameof(HomeController.Index), "Home");
    }
}
