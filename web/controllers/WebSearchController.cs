using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using web.Extensions;
using web.Infrastructure.Authentication;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.WebSearch;

namespace web.Controllers;

/// <summary>
/// Indstillinger → Websøgning: søgetjenesten (SearXNG), som værktøjet Søg på nettet bruger. Kun administratorer. Alt ligger i api
/// (WebSearchController), som også fører adgangsloggen.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class WebSearchController(IAssistantApiService assistantApi) : Controller
{
    private const string MessageKey = "WebSearch.Message";
    private const string ErrorKey = "WebSearch.Error";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var result = await assistantApi.GetWebSearchAsync(cancellationToken);
        return View(Value(result).ToIndexWebSearchViewModel(TempData[MessageKey] as string, TempData[ErrorKey] as string));
    }

    [HttpPost]
    public async Task<IActionResult> Index(IndexWebSearchViewModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var saved = await assistantApi.SaveWebSearchAsync(model.ToSaveWebSearchRequestDto(), cancellationToken);
            if (saved.IsSuccess)
            {
                TempData[MessageKey] = "Websøgningen er gemt. Klik på Test forbindelse for at se, om søgetjenesten svarer.";
                return RedirectToAction(nameof(Index));
            }

            if (saved.Outcome != ApiOutcome.BadRequest)
            {
                Value(saved);
            }

            ModelState.AddErrors(saved.Errors, [nameof(model.BaseUrl), nameof(model.NewApiKey), nameof(model.Language), nameof(model.SafeSearch),
                nameof(model.RequestTimeoutSeconds), nameof(model.ProviderType)]);
        }

        // Visningsfelterne fyldes igen. Nøglen sendes aldrig tilbage (connections.md regel 3).
        var current = await assistantApi.GetWebSearchAsync(cancellationToken);
        model.ApiKeyMustBeRetyped = !string.IsNullOrWhiteSpace(model.NewApiKey);
        model.NewApiKey = null;
        return View(model.WithOptions(Value(current)));
    }

    [HttpPost]
    public async Task<IActionResult> Test(CancellationToken cancellationToken)
    {
        var result = await assistantApi.TestWebSearchAsync(cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            TempData[ErrorKey] = "Gem søgetjenesten, før forbindelsen kan testes.";
        }
        else if (Value(result).Ok)
        {
            TempData[MessageKey] = $"Forbindelsen virker. {result.Value!.Message}";
        }
        else
        {
            TempData[ErrorKey] = $"Forbindelsen virker ikke: {result.Value!.Message}";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(CancellationToken cancellationToken)
    {
        var result = await assistantApi.DeleteWebSearchAsync(cancellationToken);
        if (result.Outcome != ApiOutcome.NotFound)
        {
            Value(result);
        }

        TempData[MessageKey] = "Søgetjenesten er fjernet. Assistenten kan ikke søge på nettet, før en ny er sat op.";
        return RedirectToAction(nameof(Index));
    }

    private static T Value<T>(ApiResult<T> result) =>
        result.IsSuccess && result.Value is not null ? result.Value : throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");

    private static void Value(ApiResult result)
    {
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");
        }
    }
}
