using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using web.Infrastructure.Authentication;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.ModelRoles;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.ModelRoles;

namespace web.Controllers;

/// <summary>
/// Indstillinger → Modelroller: hvilken model assistenten bruger til hver opgave, kontekstvinduet, Hold indlæst,
/// VRAM-budgettet pr. server og Test modeller (step 06). Al logik og beregning ligger i api. Kun administratorer.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class ModelRolesController(IAssistantApiService assistantApi) : Controller
{
    private const string MessageKey = "ModelRoles.Message";
    private const string ResultsKey = "ModelRoles.TestResults";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var overview = await assistantApi.GetModelRolesAsync(cancellationToken);
        var model = Value(overview).ToIndexModelRolesViewModel();
        model.Message = TempData[MessageKey] as string;
        if (TempData[ResultsKey] is string json)
        {
            model.TestResults = JsonSerializer.Deserialize<List<RoleTestResultViewModel>>(json) ?? [];
        }

        return View(await WithEmbeddingStatusAsync(model, cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> Index(IndexModelRolesViewModel model, CancellationToken cancellationToken)
    {
        var overview = Value(await assistantApi.GetModelRolesAsync(cancellationToken));
        if (!ModelState.IsValid)
        {
            return View(await WithEmbeddingStatusAsync(overview.ToIndexModelRolesViewModel(model), cancellationToken));
        }

        var result = await assistantApi.SaveModelRolesAsync(model.ToSaveModelRolesRequestDto(overview), cancellationToken);
        if (result.Outcome == ApiOutcome.BadRequest)
        {
            var view = overview.ToIndexModelRolesViewModel(model, result.Errors);
            view.Error = "Rollerne er ikke gemt. Se fejlene ved rollerne herunder.";
            return View(await WithEmbeddingStatusAsync(view, cancellationToken));
        }

        Value(result);
        TempData[MessageKey] = "Modelrollerne er gemt.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Test modeller uden JavaScript: tester alle roller og viser resultatet på siden (kan tage flere minutter).</summary>
    [HttpPost]
    public async Task<IActionResult> Test(CancellationToken cancellationToken)
    {
        var results = Value(await assistantApi.TestModelRolesAsync(null, cancellationToken));
        TempData[ResultsKey] = JsonSerializer.Serialize(results.ToRoleTestResultViewModels());
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Test af én rolle som JSON (js/model-roles.js), så siden kan vise resultaterne, efterhånden som de kommer.</summary>
    [HttpPost]
    public async Task<IActionResult> TestRole(string role, CancellationToken cancellationToken)
    {
        var results = await assistantApi.TestModelRolesAsync(role, cancellationToken);
        return results.Outcome == ApiOutcome.BadRequest ? BadRequest() : Json(Value(results).ToRoleTestResultViewModels());
    }

    /// <summary>Søgeindekset med embeddings under rollen Embeddings (step 25). Svarer api ikke, vises siden uden linjen.</summary>
    private async Task<IndexModelRolesViewModel> WithEmbeddingStatusAsync(IndexModelRolesViewModel model, CancellationToken cancellationToken)
    {
        var status = await assistantApi.GetEmbeddingStatusAsync(cancellationToken);
        model.EmbeddingStatus = status.IsSuccess && status.Value is not null ? status.Value.ToEmbeddingStatusViewModel() : null;
        return model;
    }

    private static T Value<T>(ApiResult<T> result) =>
        result.IsSuccess && result.Value is not null ? result.Value : throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");
}
