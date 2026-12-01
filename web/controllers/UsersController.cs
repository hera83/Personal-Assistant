using web.Infrastructure.Authentication;
using web.Infrastructure.Logging;
using web.Managers.Users.Dtos;
using web.Managers.Users.Interfaces;
using web.Repositories.Users.Interfaces;
using web.ViewModels.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace web.Controllers;

[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class UsersController(IUserRepository userRepository, IUserManager userManager, ILogger<UsersController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var users = await userRepository.GetAllAsync(cancellationToken);
        return View(users.ToIndexUsersViewModel(UserPrincipalFactory.GetUserId(User)));
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateUsersViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(CreateUsersViewModel model, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(model.Email) && await userRepository.EmailTakenAsync(model.Email, null, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Email), "E-mailen bruges allerede af en anden bruger.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userRepository.CreateAsync(model.ToCreateUserDto(), cancellationToken);
        if (user is null)
        {
            ModelState.AddModelError(nameof(model.UserName), "Brugernavnet findes allerede.");
            return View(model);
        }

        logger.LogAudit("CreateUser", $"User:{user.Id}", CurrentUserId());
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        return View(user.ToEditUsersViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, EditUsersViewModel model, CancellationToken cancellationToken)
    {
        // En administrator kan ikke deaktivere sig selv eller fjerne sin egen admin-rettighed (cookieauth.md regel 7).
        if (id == UserPrincipalFactory.GetUserId(User) && (!model.IsActive || !model.IsAdmin))
        {
            ModelState.AddModelError(string.Empty, "Du kan ikke deaktivere dig selv eller fjerne din egen administratorrettighed.");
        }

        if (!string.IsNullOrWhiteSpace(model.Email) && await userRepository.EmailTakenAsync(model.Email, id, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Email), "E-mailen bruges allerede af en anden bruger.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var updated = await userRepository.UpdateAsync(id, model.ToUpdateUserDto(), cancellationToken);
        if (updated is null)
        {
            return NotFound();
        }

        logger.LogAudit("UpdateUser", $"User:{id}", CurrentUserId());
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> ResetPassword(Guid id, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        return View(user.ToResetPasswordUsersViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> ResetPassword(Guid id, ResetPasswordUsersViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (!await userRepository.SetPasswordAsync(id, model.NewPassword, cancellationToken))
        {
            return NotFound();
        }

        logger.LogAudit("ResetPassword", $"User:{id}", CurrentUserId());
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        // En administrator kan ikke slette sig selv (cookieauth.md regel 7).
        if (id == UserPrincipalFactory.GetUserId(User))
        {
            return BadRequest();
        }

        // Brugerens data i api slettes også (web/managers/Users/).
        var result = await userManager.DeleteAsync(id, cancellationToken);
        if (result == DeleteUserResult.Deleted)
        {
            logger.LogAudit("DeleteUser", $"User:{id}", CurrentUserId());
        }

        return result switch
        {
            DeleteUserResult.Deleted => RedirectToAction(nameof(Index)),
            DeleteUserResult.Forbidden => Forbid(),
            _ => NotFound()
        };
    }

    private string CurrentUserId() => UserPrincipalFactory.GetUserId(User)?.ToString() ?? "-";
}
