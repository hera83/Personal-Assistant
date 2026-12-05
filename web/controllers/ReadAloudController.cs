using Microsoft.AspNetCore.Mvc;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.ReadAloud;

namespace web.Controllers;

/// <summary>
/// Oplæsning under Indstillinger (step 58): Prøv oplæsningen (Vis uden JavaScript og Lyt med), Mine forkortelser med Tilføj, Ret og Slet,
/// og de indbyggede forkortelser. Ændringer sender tilbage til siden med beskeden (Post/Redirect/Get). Vis ændrer intet og viser siden
/// direkte med resultatet.
/// </summary>
public class ReadAloudController(IAssistantApiService assistantApi) : Controller
{
    public const string MessageKey = "ReadAloud.Message";
    public const string ErrorKey = "ReadAloud.Error";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await IndexAsync(null, cancellationToken));

    /// <summary>Vis: teksten, som den læses op. Ændrer intet, så siden vises direkte.</summary>
    [HttpPost]
    public async Task<IActionResult> Preview([Bind(Prefix = "Preview")] PreviewReadAloudViewModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await assistantApi.PreviewReadAloudAsync(model.ToReadAloudTextRequestDto(), cancellationToken);
            if (result.Outcome == ApiOutcome.BadRequest)
            {
                ModelState.AddModelError("Preview.Text", result.Errors.SelectMany(x => x.Value).FirstOrDefault() ?? result.Message ?? "Teksten kan ikke vises.");
            }
            else
            {
                model.Sentences = Value(result).ToPreviewSentenceViewModels();
            }
        }

        return View(nameof(Index), await IndexAsync(model, cancellationToken));
    }

    /// <summary>Lyt (JSON fra js/read-aloud-settings.js): teksten som WAV med brugerens stemme, eller en besked.</summary>
    [HttpPost]
    public async Task<IActionResult> Speak([FromBody] SpeakReadAloudViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new ReadAloudErrorViewModel
            {
                Message = ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage).FirstOrDefault() ?? "Skriv en tekst, du vil høre."
            });
        }

        var result = await assistantApi.SpeakReadAloudAsync(model.ToReadAloudTextRequestDto(), cancellationToken);
        if (result.IsSuccess && result.Value is { } audio)
        {
            Response.Headers.XContentTypeOptions = "nosniff";
            return File(audio.Content, "audio/wav");
        }

        var error = new ReadAloudErrorViewModel
        {
            Message = result.Errors.SelectMany(x => x.Value).FirstOrDefault() ?? result.Message ?? "Teksten kan ikke læses op lige nu."
        };
        return result.Outcome switch
        {
            ApiOutcome.BadRequest => BadRequest(error),
            ApiOutcome.Conflict => Conflict(error),
            _ => StatusCode(StatusCodes.Status502BadGateway, error)
        };
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateReadAloudViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(CreateReadAloudViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await assistantApi.CreateSpeechAbbreviationAsync(model.ToSaveSpeechAbbreviationRequestDto(), cancellationToken);
        if (!Saved(result, model))
        {
            return View(model);
        }

        TempData[MessageKey] = $"»{Value(result).Abbreviation}« læses nu op som »{Value(result).Expansion}«.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.GetSpeechAbbreviationAsync(id, cancellationToken);
        return result.Outcome == ApiOutcome.NotFound ? NotFound() : View(Value(result).ToEditReadAloudViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, EditReadAloudViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await assistantApi.UpdateSpeechAbbreviationAsync(id, model.ToSaveSpeechAbbreviationRequestDto(), cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        if (!Saved(result, model))
        {
            return View(model);
        }

        TempData[MessageKey] = $"»{Value(result).Abbreviation}« er rettet og læses op som »{Value(result).Expansion}«.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.DeleteSpeechAbbreviationAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            TempData[ErrorKey] = "Forkortelsen findes ikke længere.";
        }
        else
        {
            Value(result);
            TempData[MessageKey] = "Forkortelsen er slettet.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<IndexReadAloudViewModel> IndexAsync(PreviewReadAloudViewModel? preview, CancellationToken cancellationToken)
    {
        var own = Value(await assistantApi.GetSpeechAbbreviationsAsync(cancellationToken));
        var builtIn = Value(await assistantApi.GetBuiltInSpeechAbbreviationsAsync(cancellationToken));
        return own.ToIndexReadAloudViewModel(builtIn, preview, TempData[MessageKey] as string, TempData[ErrorKey] as string);
    }

    /// <summary>Gemt, eller fejlene fra api lagt ved felterne: 409 (findes allerede) ved forkortelsen og 400 ved de felter, api nævner.</summary>
    private bool Saved<T>(ApiResult<T> result, SpeechAbbreviationFormViewModel model)
    {
        switch (result.Outcome)
        {
            case ApiOutcome.Conflict:
                ModelState.AddModelError(nameof(model.Abbreviation), result.Message ?? "Du har allerede forkortelsen.");
                return false;
            case ApiOutcome.BadRequest:
                ModelState.AddErrors(result.Errors, [nameof(model.Abbreviation), nameof(model.Expansion)]);
                return false;
            default:
                return true;
        }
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
