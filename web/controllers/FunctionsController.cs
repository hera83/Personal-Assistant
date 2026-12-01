using Microsoft.AspNetCore.Mvc;
using web.Extensions;
using web.Infrastructure.Authentication;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.Functions;

namespace web.Controllers;

/// <summary>
/// Indstillinger → Funktioner: hvad assistenten må gøre (tools.md regel 8). Alle brugere vælger deres egne tilladelser,
/// og administratorer kan slå et værktøj fra for alle. Al logik ligger i api.
/// </summary>
public class FunctionsController(IAssistantApiService assistantApi) : Controller
{
    private const string MessageKey = "Functions.Message";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var tools = Value(await assistantApi.GetToolsAsync(cancellationToken));
        return View(tools.ToIndexFunctionsViewModel(IsAdmin, TempData[MessageKey] as string));
    }

    [HttpPost]
    public async Task<IActionResult> Index(IndexFunctionsViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return await ShowAgainAsync(model, cancellationToken);
        }

        // En administrators valg for alle gemmes først, så siden bagefter viser begge dele.
        if (IsAdmin)
        {
            var policy = await assistantApi.UpdateToolPolicyAsync(model.ToUpdateToolPolicyRequestDto(), cancellationToken);
            if (policy.Outcome == ApiOutcome.BadRequest)
            {
                ModelState.AddErrors(policy.Errors);
                return await ShowAgainAsync(model, cancellationToken);
            }

            Value(policy);
        }

        var permissions = await assistantApi.UpdateToolPermissionsAsync(model.ToUpdateToolPermissionsRequestDto(), cancellationToken);
        if (permissions.Outcome == ApiOutcome.BadRequest)
        {
            ModelState.AddErrors(permissions.Errors);
            return await ShowAgainAsync(model, cancellationToken);
        }

        Value(permissions);
        TempData[MessageKey] = "Funktionerne er gemt.";
        return RedirectToAction(nameof(Index));
    }

    private bool IsAdmin => User.IsInRole(UserClaimTypes.AdminRole);

    private async Task<IActionResult> ShowAgainAsync(IndexFunctionsViewModel model, CancellationToken cancellationToken)
    {
        model.Refill(Value(await assistantApi.GetToolsAsync(cancellationToken)), IsAdmin);
        return View(model);
    }

    private static T Value<T>(ApiResult<T> result) =>
        result.IsSuccess && result.Value is not null ? result.Value : throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");
}
