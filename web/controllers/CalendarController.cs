using Microsoft.AspNetCore.Mvc;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Calendar;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.Calendar;

namespace web.Controllers;

/// <summary>
/// Kalender (step 21): visningerne Dag, Uge, Måned og Dagsorden (?visning=dag&amp;dato=2026-12-03), Ny aftale, Ret aftale (hele serien),
/// aflysning af én gang af en aftale, der gentages, og sletning. Dato og klokkeslæt er lokal tid og sendes til api i UTC. Alt sender tilbage til
/// kalenderen med beskeden (Post/Redirect/Get). Påmindelserne før aftalerne kommer fra api's notifikationsjob.
/// </summary>
public class CalendarController(IAssistantApiService assistantApi) : Controller
{
    public const string MessageKey = "Calendar.Message";
    public const string ErrorKey = "Calendar.Error";

    [HttpGet]
    public async Task<IActionResult> Index(string? visning, string? dato, CancellationToken cancellationToken)
    {
        var view = CalendarViewModelMapper.ParseView(visning);
        var today = CalendarViewModelMapper.Today(DateTime.UtcNow);
        var date = CalendarViewModelMapper.ParseDate(dato) ?? today;
        var (from, to) = CalendarViewModelMapper.Period(view, date);
        var occurrences = Value(await assistantApi.GetCalendarOccurrencesAsync(CalendarViewModelMapper.StartUtc(from), CalendarViewModelMapper.StartUtc(to),
            cancellationToken));
        return View(occurrences.ToIndexCalendarViewModel(view, date, today, TempData[MessageKey] as string, TempData[ErrorKey] as string));
    }

    [HttpGet]
    public IActionResult New(string? dato, string? visning) =>
        View(CalendarViewModelMapper.ToNewCalendarViewModel(CalendarViewModelMapper.ParseDate(dato), visning, DateTime.UtcNow));

    [HttpPost]
    public async Task<IActionResult> New(NewCalendarViewModel model, CancellationToken cancellationToken)
    {
        var request = ToRequest(model);
        if (request is null)
        {
            return View(model.WithOptions());
        }

        var result = await assistantApi.CreateCalendarEventAsync(request, cancellationToken);
        if (result.Outcome == ApiOutcome.BadRequest)
        {
            ModelState.AddErrors(CalendarViewModelMapper.ToFormErrors(result.Errors), CalendarViewModelMapper.FormFields);
            return View(model.WithOptions());
        }

        var created = Value(result);
        TempData[MessageKey] = CalendarViewModelMapper.SavedText(created, "oprettet");
        return RedirectToAction(nameof(Index), new { visning = model.Visning, dato = CalendarViewModelMapper.Text(CalendarViewModelMapper.FirstDate(created)) });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, string? dato, string? visning, CancellationToken cancellationToken)
    {
        var result = await assistantApi.GetCalendarEventAsync(id, cancellationToken);
        return result.Outcome == ApiOutcome.NotFound
            ? NotFound()
            : View(Value(result).ToEditCalendarViewModel(CalendarViewModelMapper.ParseDate(dato), visning));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, EditCalendarViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        var request = ToRequest(model);
        if (request is null)
        {
            return await EditAgainAsync(model, cancellationToken);
        }

        var result = await assistantApi.UpdateCalendarEventAsync(id, request, cancellationToken);
        switch (result.Outcome)
        {
            case ApiOutcome.NotFound:
                return NotFound();
            case ApiOutcome.BadRequest:
                ModelState.AddErrors(CalendarViewModelMapper.ToFormErrors(result.Errors), CalendarViewModelMapper.FormFields);
                return await EditAgainAsync(model, cancellationToken);
        }

        // En aftale, der gentages, viser kalenderen på den dag, brugeren kom fra. Ellers på aftalens (evt. nye) dag.
        var updated = Value(result);
        TempData[MessageKey] = CalendarViewModelMapper.SavedText(updated, "gemt");
        var back = updated.Recurrence != "None" && model.OccurrenceDate is { } occurrence ? occurrence : CalendarViewModelMapper.FirstDate(updated);
        return RedirectToAction(nameof(Index), new { visning = model.Visning, dato = CalendarViewModelMapper.Text(back) });
    }

    /// <summary>Aflyser én gang (dato) af en aftale, der gentages. De andre gange bliver.</summary>
    [HttpPost]
    public async Task<IActionResult> CancelOccurrence(Guid id, string? dato, string? visning, CancellationToken cancellationToken)
    {
        if (CalendarViewModelMapper.ParseDate(dato) is not { } date)
        {
            return BadRequest();
        }

        var result = await assistantApi.CancelCalendarOccurrenceAsync(id, new CancelCalendarOccurrenceRequestDto { Date = date }, cancellationToken);
        switch (result.Outcome)
        {
            case ApiOutcome.NotFound:
                TempData[ErrorKey] = "Aftalen findes ikke længere.";
                break;
            case ApiOutcome.BadRequest:
                TempData[ErrorKey] = "Aftalen er ikke den dag.";
                break;
            default:
                Value(result);
                TempData[MessageKey] = $"Aftalen er aflyst {CalendarViewModelMapper.DayText(date)}. De andre gange bliver.";
                break;
        }

        return RedirectToAction(nameof(Index), new { visning = visning is null ? null : CalendarViewModelMapper.ParseView(visning), dato = CalendarViewModelMapper.Text(date) });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, string? dato, string? visning, CancellationToken cancellationToken)
    {
        var result = await assistantApi.DeleteCalendarEventAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            TempData[ErrorKey] = "Aftalen findes ikke længere.";
        }
        else
        {
            Value(result);
            TempData[MessageKey] = "Aftalen er slettet.";
        }

        var date = CalendarViewModelMapper.ParseDate(dato);
        return RedirectToAction(nameof(Index), new
        {
            visning = visning is null ? null : CalendarViewModelMapper.ParseView(visning),
            dato = date is null ? null : CalendarViewModelMapper.Text(date.Value)
        });
    }

    /// <summary>Ret aftale igen med fejlene: felterne, der kun vises, hentes igen (controllers.md regel 33).</summary>
    private async Task<IActionResult> EditAgainAsync(EditCalendarViewModel model, CancellationToken cancellationToken)
    {
        var saved = await assistantApi.GetCalendarEventAsync(model.Id, cancellationToken);
        if (saved.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        return View(model.WithSaved(Value(saved)).WithOptions());
    }

    /// <summary>Aftalen til api, når felterne kan læses. Ellers fejlene ved felterne.</summary>
    private SaveCalendarEventRequestDto? ToRequest(CalendarFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return null;
        }

        var (request, errors) = model.ToSaveCalendarEventRequestDto();
        foreach (var (field, message) in errors)
        {
            ModelState.AddModelError(field, message);
        }

        return request;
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
