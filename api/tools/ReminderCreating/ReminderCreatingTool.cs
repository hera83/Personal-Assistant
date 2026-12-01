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
        AIFunctionFactory.Create(CreateReminderAsync, "create_reminder",
            "Creates a reminder for the user. It arrives as a notification at the time. Give either inMinutes (for example 2 for \"in 2 minutes\" " +
            "or 60 for \"in an hour\") or dueAt as Danish local time YYYY-MM-DDTHH:mm (use the date tool for times like \"tomorrow at 9\"). " +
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
        var when = minutes is { } n ? (n == 1 ? "om 1 minut" : $"om {n} minutter")
            : ReminderToolTexts.TryParseLocal(dueAt, out var local) ? ReminderToolTexts.DanishText(local)
            : dueAt ?? string.Empty;
        return $"Opret påmindelsen »{text}« {when}{ReminderToolTexts.RecurrenceText(String(arguments, "recurrence"))}".TrimEnd();
    }

    private async Task<CreatedReminderDto> CreateReminderAsync(
        AIFunctionArguments arguments,
        [Description("What to remind the user about, in the user's words, e.g. \"tjekke backup\".")] string text,
        [Description("Minutes from now, e.g. 2. Use this or dueAt.")] int? inMinutes = null,
        [Description("Danish local time as YYYY-MM-DDTHH:mm. Use this or inMinutes.")] string? dueAt = null,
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
            due = ReminderToolTexts.TryParseLocal(dueAt, out var local)
                ? ReminderSchedule.ToUtc(local, zone)
                : throw new ToolException("dueAt skal være dansk tid som YYYY-MM-DDTHH:mm, fx 2026-12-04T09:00.");
        }
        else
        {
            throw new ToolException("Giv tidspunktet som inMinutes eller dueAt (dansk tid som YYYY-MM-DDTHH:mm).");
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
            Recurrence = ReminderToolTexts.Name(reminder.Recurrence)
        };
    }

    private static string? String(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
