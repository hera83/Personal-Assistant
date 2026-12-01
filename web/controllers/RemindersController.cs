using Microsoft.AspNetCore.Mvc;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.Reminders;

namespace web.Controllers;

/// <summary>
/// Påmindelser (step 19), fanen ved siden af Notifikationer: de kommende og de afsluttede, Ny påmindelse, Ret, Udsæt og Slet. Dato og
/// klokkeslæt er lokal tid og sendes til api i UTC. Alt sender tilbage til listen med beskeden (Post/Redirect/Get).
/// </summary>
public class RemindersController(IAssistantApiService assistantApi) : Controller
{
    public const string MessageKey = "Reminders.Message";
    public const string ErrorKey = "Reminders.Error";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(Value(await assistantApi.GetRemindersAsync(cancellationToken))
            .ToIndexRemindersViewModel(DateTime.UtcNow, TempData[MessageKey] as string, TempData[ErrorKey] as string));

    [HttpGet]
    public IActionResult New() => View(RemindersViewModelMapper.ToNewRemindersViewModel(DateTime.UtcNow));

    [HttpPost]
    public async Task<IActionResult> New(NewRemindersViewModel model, CancellationToken cancellationToken)
    {
        var dueAt = CheckTime(model);
        if (!ModelState.IsValid || dueAt is null)
        {
            return View(model.WithOptions());
        }

        var result = await assistantApi.CreateReminderAsync(model.ToSaveReminderRequestDto(dueAt.Value), cancellationToken);
        if (result.Outcome == ApiOutcome.BadRequest)
        {
            ModelState.AddErrors(result.Errors, [nameof(model.Text), nameof(model.Recurrence)]);
            return View(model.WithOptions());
        }

        TempData[MessageKey] = $"Påmindelsen kommer {Value(result).DueAt.ToReminderDisplay(DateTime.UtcNow)}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.GetReminderAsync(id, cancellationToken);
        return result.Outcome == ApiOutcome.NotFound ? NotFound() : View(Value(result).ToEditRemindersViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, EditRemindersViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        var dueAt = CheckTime(model);
        if (!ModelState.IsValid || dueAt is null)
        {
            return View(model.WithOptions());
        }

        var result = await assistantApi.UpdateReminderAsync(id, model.ToSaveReminderRequestDto(dueAt.Value), cancellationToken);
        switch (result.Outcome)
        {
            case ApiOutcome.NotFound:
                return NotFound();
            case ApiOutcome.BadRequest:
                ModelState.AddErrors(result.Errors, [nameof(model.Text), nameof(model.Recurrence)]);
                return View(model.WithOptions());
        }

        TempData[MessageKey] = $"Påmindelsen er rettet og kommer {Value(result).DueAt.ToReminderDisplay(DateTime.UtcNow)}.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Udsæt (til = 10m, 1h eller imorgen). En afsluttet påmindelse bliver aktiv igen.</summary>
    [HttpPost]
    public async Task<IActionResult> Snooze(Guid id, string? til, CancellationToken cancellationToken)
    {
        if (RemindersViewModelMapper.SnoozeUntil(til, DateTime.UtcNow) is not { } dueAt)
        {
            return BadRequest();
        }

        var result = await assistantApi.SnoozeReminderAsync(id, RemindersViewModelMapper.ToSnoozeReminderRequestDto(dueAt), cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            TempData[ErrorKey] = "Påmindelsen findes ikke længere.";
        }
        else
        {
            TempData[MessageKey] = $"Påmindelsen kommer igen {Value(result).DueAt.ToReminderDisplay(DateTime.UtcNow)}.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.DeleteReminderAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            TempData[ErrorKey] = "Påmindelsen findes ikke længere.";
        }
        else
        {
            Value(result);
            TempData[MessageKey] = "Påmindelsen er slettet.";
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Tidspunktet i UTC, når dato og klokkeslæt kan læses og er i fremtiden. Ellers en fejl ved feltet.</summary>
    private DateTime? CheckTime(ReminderFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return null;
        }

        var dueAt = model.DueAtUtc();
        if (dueAt is null)
        {
            ModelState.AddModelError(nameof(model.Time), "Skriv klokkeslættet som tt:mm.");
            return null;
        }

        if (dueAt <= DateTime.UtcNow)
        {
            ModelState.AddModelError(nameof(model.Time), "Tidspunktet skal være i fremtiden.");
            return null;
        }

        return dueAt;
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
