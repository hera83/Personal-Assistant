using Microsoft.AspNetCore.Mvc;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.Memory;

namespace web.Controllers;

/// <summary>
/// Siden Hukommelse (step 13): det, assistenten husker om brugeren, filtreret på kategori, forslagene fra samtalerne med Godkend og Afvis,
/// og Tilføj hukommelse, ret og slet. Alt ligger i api og gælder den indloggede bruger. Ændringer sker kun med POST (Post/Redirect/Get).
/// </summary>
public class MemoryController(IAssistantApiService assistantApi) : Controller
{
    private const string MessageKey = "Memory.Message";
    private const string ErrorKey = "Memory.Error";

    [HttpGet]
    public async Task<IActionResult> Index(string? kategori, CancellationToken cancellationToken)
    {
        var overview = Value(await assistantApi.GetMemoryAsync(cancellationToken));
        return View(overview.ToIndexMemoryViewModel(MemoryViewModelMapper.CategoryFromSlug(kategori), TempData[MessageKey] as string, TempData[ErrorKey] as string));
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateMemoryViewModel().Refill());

    [HttpPost]
    public async Task<IActionResult> Create(CreateMemoryViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model.Refill());
        }

        var result = await assistantApi.CreateMemoryAsync(model.ToCreateMemoryRequestDto(), cancellationToken);
        if (!result.IsSuccess)
        {
            AddErrors(result, nameof(model.Category), nameof(model.Text));
            return View(model.Refill());
        }

        TempData[MessageKey] = "Hukommelsen er gemt. Assistenten bruger den fra nu af.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var item = Value(await assistantApi.GetMemoryAsync(cancellationToken)).Items.FirstOrDefault(x => x.Id == id);
        return item is null ? NotFound() : View(item.ToEditMemoryViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, EditMemoryViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            return View(model.Refill());
        }

        var result = await assistantApi.UpdateMemoryAsync(id, model.ToUpdateMemoryRequestDto(), cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        if (!result.IsSuccess)
        {
            AddErrors(result, nameof(model.Category), nameof(model.Text));
            return View(model.Refill());
        }

        TempData[MessageKey] = "Hukommelsen er rettet.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken)
    {
        Report(await assistantApi.ApproveMemoryAsync(id, cancellationToken), "Forslaget er godkendt. Assistenten bruger det fra nu af.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Afvis et forslag: det slettes og foreslås ikke igen ud fra de samme beskeder.</summary>
    [HttpPost]
    public async Task<IActionResult> Reject(Guid id, CancellationToken cancellationToken)
    {
        Report(await assistantApi.DeleteMemoryAsync(id, cancellationToken), "Forslaget er afvist.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, string? kategori, CancellationToken cancellationToken)
    {
        Report(await assistantApi.DeleteMemoryAsync(id, cancellationToken), "Hukommelsen er slettet.");
        return RedirectToAction(nameof(Index), new { kategori = string.IsNullOrWhiteSpace(kategori) ? null : kategori });
    }

    private void Report(ApiResult result, string message)
    {
        if (result.Outcome == ApiOutcome.NotFound)
        {
            TempData[ErrorKey] = "Hukommelsen findes ikke længere.";
            return;
        }

        Value(result);
        TempData[MessageKey] = message;
    }

    /// <summary>Valideringsfejl og "Det huskes allerede." (409) vises i formularen. Andre fejl er uventede.</summary>
    private void AddErrors(ApiResult result, params string[] fields)
    {
        if (result.Outcome == ApiOutcome.Conflict)
        {
            ModelState.AddModelError(nameof(CreateMemoryViewModel.Text), result.Message ?? "Det huskes allerede.");
            return;
        }

        if (result.Outcome != ApiOutcome.BadRequest)
        {
            Value(result);
        }

        ModelState.AddErrors(result.Errors, fields);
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
