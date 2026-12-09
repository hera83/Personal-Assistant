using System.ComponentModel;
using System.Text.Json;
using api.Data.Models;
using api.Managers.Notifications;
using api.Repositories.Reminders.Dtos;
using api.Repositories.Reminders.Interfaces;
using api.Tools.ReminderCreating.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.ReminderCreating;

/// <summary>
/// Opret påmindelse (step 19): en påmindelse til brugeren selv om et antal minutter eller på et tidspunkt i dansk tid, evt. hver dag, uge eller
/// måned. Den kommer som notifikation og push. Ændrer noget (Effect = Change), men opretter kun det, brugeren har bedt om, til brugeren selv,
/// og sender intet til andre. Derfor er standarden Tillad automatisk (DefaultMode, tools.md regel 8). Efter indhold udefra spørger det stadig (regel 11).
/// </summary>
public class ReminderCreatingTool(IReminderRepository reminders, TimeProvider time) : ITool
{
    public const string Title = "Opret påmindelse";
    public const string ToolName = "reminders_create";

    /// <summary>Funktionen til modellen. Samtalen kalder den også, når en påmindelse er en skriveopgave (step 93).</summary>
    public const string FunctionName = "create_reminder";
    /// <summary>Den længste tid frem, en påmindelse kan oprettes med inMinutes (et år).</summary>
    public const int MaxMinutes = 366 * 24 * 60;

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Opretter en påmindelse til dig på et tidspunkt, evt. hver dag, uge eller måned. Den kommer som notifikation og push.";
    public ToolEffect Effect => ToolEffect.Change;
    public ToolPermissionMode DefaultMode => ToolPermissionMode.Allow;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(CreateReminderAsync, FunctionName,
            "Creates a real reminder for the user: it arrives as a notification and a push at the time. Use it whenever the user says \"husk mig på\", " +
            "\"mind mig om\", \"påmind mig\" or asks to be told something at a time or after a while, and never use remember for that. " +
            "Give either inMinutes (for example 2 for \"in 2 minutes\" or 60 for \"in an hour\") or dueAt: a clock time like 15:00, a weekday and " +
            "clock like \"mandag 08:00\", Danish local time or UTC with Z (use the date tool for a day like \"tomorrow at 9\"). " +
            "recurrence is none, daily, weekly or monthly.")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        var text = String(arguments, "text")?.Trim() ?? string.Empty;
        var minutes = arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty("inMinutes", out var value) && value.ValueKind == JsonValueKind.Number &&
                      value.TryGetInt32(out var number) && number != 0
            ? number
            : (int?)null;
        var dueAt = String(arguments, "dueAt");
        var zone = time.LocalTimeZone;
        var when = minutes is { } n ? (n == 1 ? "om 1 minut" : $"om {n} minutter")
            : ReminderToolTexts.TryResolveDue(dueAt, time.GetUtcNow().UtcDateTime, zone, out var dueUtc, out _)
                ? ReminderToolTexts.DanishText(ReminderSchedule.ToLocal(dueUtc, zone))
            : dueAt ?? string.Empty;
        return $"Opret påmindelsen »{text}« {when}{ReminderToolTexts.RecurrenceText(String(arguments, "recurrence"))}".TrimEnd();
    }

    private async Task<CreatedReminderDto> CreateReminderAsync(
        AIFunctionArguments arguments,
        [Description("What to remind the user about, in the user's words, e.g. \"tjekke backup\".")] string text,
        [Description("Minutes from now, e.g. 2. Use this or dueAt.")] int? inMinutes = null,
        [Description("A clock time like 15:00 (the next time the clock shows it), a weekday and clock like \"mandag 08:00\" (the next Monday at 8), Danish local time YYYY-MM-DDTHH:mm, or UTC with Z like 2026-12-10T08:00Z. Use this or inMinutes.")] string? dueAt = null,
        [Description("none, daily, weekly or monthly. Default none.")] string? recurrence = null,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var reminderText = text?.Trim() ?? string.Empty;
        if (reminderText.Length == 0)
        {
            throw new ToolException("Skriv, hvad påmindelsen handler om (text).");
        }

        if (reminderText.Length > 500)
        {
            throw new ToolException("Teksten må højst være 500 tegn.");
        }

        var zone = time.LocalTimeZone;
        var now = time.GetUtcNow().UtcDateTime;
        DateTime due;
        if (inMinutes is not null && !string.IsNullOrWhiteSpace(dueAt))
        {
            throw new ToolException("Brug enten inMinutes eller dueAt, ikke begge.");
        }

        if (inMinutes is { } minutes)
        {
            due = minutes is >= 1 and <= MaxMinutes
                ? now.AddMinutes(minutes)
                : throw new ToolException($"inMinutes skal være mellem 1 og {MaxMinutes}.");
        }
        else if (!string.IsNullOrWhiteSpace(dueAt))
        {
            due = ReminderToolTexts.TryResolveDue(dueAt, now, zone, out var resolved, out var error)
                ? resolved
                : throw new ToolException(error ?? "dueAt kan ikke læses.");
        }
        else
        {
            throw new ToolException(
                "Giv tidspunktet som inMinutes eller dueAt (et klokkeslæt som 15:00, en ugedag og et klokkeslæt som mandag 08:00 eller dansk tid som " +
                "YYYY-MM-DDTHH:mm). En gentagen påmindelse skal også have det første tidspunkt: »hver mandag kl. 8« er dueAt »mandag 08:00« og recurrence weekly, " +
                "og »hver dag kl. 7« er dueAt »07:00« og recurrence daily.");
        }

        if (due <= now)
        {
            throw new ToolException("Tidspunktet er passeret. Find klokken med værktøjet Tid og dato, og giv et tidspunkt i fremtiden.");
        }

        var parsedRecurrence = ReminderToolTexts.ParseRecurrence(recurrence);
        var reminder = await reminders.CreateAsync(context.UserId, new CreateReminderDto
        {
            Text = reminderText,
            DueAt = due,
            Recurrence = parsedRecurrence,
            Source = ReminderSource.Assistant
        }, cancellationToken);
        return new CreatedReminderDto
        {
            ReminderId = reminder.Id,
            Text = reminder.Text,
            DueAt = ReminderToolTexts.Local(reminder.DueAt, zone),
            Weekday = ReminderToolTexts.Weekday(reminder.DueAt, zone),
            Recurrence = ReminderToolTexts.Name(reminder.Recurrence),
            Message = ReminderToolTexts.CreatedMessage(reminder.Text, ReminderSchedule.ToLocal(reminder.DueAt, zone), parsedRecurrence)
        };
    }

    private static string? String(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
