using System.Globalization;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Reminders;

namespace web.ViewModels.Reminders;

public static class RemindersViewModelMapper
{
    public static readonly (string Value, string Name)[] Recurrences =
        [("None", "Gentages ikke"), ("Daily", "Hver dag"), ("Weekly", "Hver uge"), ("Monthly", "Hver måned")];

    /// <summary>Knapperne Udsæt: om 10 minutter, om 1 time og i morgen kl. 9 (lokal tid).</summary>
    public static readonly (string Value, string Name)[] SnoozeOptions = [("10m", "10 min."), ("1h", "1 time"), ("imorgen", "I morgen kl. 9")];

    public static IndexRemindersViewModel ToIndexRemindersViewModel(this List<ReminderDto> reminders, DateTime nowUtc, string? message, string? error) => new()
    {
        Active = reminders.Where(x => x.Status != "Done").OrderBy(x => x.DueAt).Select(x => x.ToReminderItemViewModel(nowUtc)).ToList(),
        Done = reminders.Where(x => x.Status == "Done").Select(x => x.ToReminderItemViewModel(nowUtc)).ToList(),
        Message = message,
        Error = error
    };

    public static NewRemindersViewModel ToNewRemindersViewModel(DateTime nowUtc)
    {
        // Standard: næste hele time i lokal tid.
        var local = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc).ToLocalTime();
        var next = local.Date.AddHours(local.Hour + 1);
        return new NewRemindersViewModel
        {
            Date = DateOnly.FromDateTime(next),
            Time = next.ToString("HH:mm", CultureInfo.InvariantCulture)
        }.WithOptions();
    }

    public static EditRemindersViewModel ToEditRemindersViewModel(this ReminderDto reminder)
    {
        var local = DateTime.SpecifyKind(reminder.DueAt, DateTimeKind.Utc).ToLocalTime();
        return new EditRemindersViewModel
        {
            Id = reminder.Id,
            Text = reminder.Text,
            Date = DateOnly.FromDateTime(local),
            Time = local.ToString("HH:mm", CultureInfo.InvariantCulture),
            Recurrence = reminder.Recurrence
        }.WithOptions();
    }

    /// <summary>Valgene til Gentag. Bruges også, når formularen vises igen med en fejl.</summary>
    public static T WithOptions<T>(this T model) where T : ReminderFormViewModel
    {
        model.RecurrenceOptions = Recurrences.Select(x => new RecurrenceOptionViewModel { Value = x.Value, Name = x.Name }).ToList();
        return model;
    }

    /// <summary>Dato og klokkeslæt i lokal tid som UTC, eller null, når de mangler eller ikke kan læses.</summary>
    public static DateTime? DueAtUtc(this ReminderFormViewModel model) =>
        model.Date is { } date && TimeOnly.TryParseExact(model.Time?.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
            ? date.ToDateTime(time).LocalToUtc()
            : null;

    public static SaveReminderRequestDto ToSaveReminderRequestDto(this ReminderFormViewModel model, DateTime dueAtUtc) => new()
    {
        Text = model.Text.Trim(),
        DueAt = dueAtUtc,
        Recurrence = Recurrences.Any(x => x.Value == model.Recurrence) ? model.Recurrence : "None"
    };

    /// <summary>Tidspunktet for Udsæt, eller null for et ukendt valg.</summary>
    public static DateTime? SnoozeUntil(string? option, DateTime nowUtc) => option switch
    {
        "10m" => nowUtc.AddMinutes(10),
        "1h" => nowUtc.AddHours(1),
        "imorgen" => DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc).ToLocalTime().Date.AddDays(1).AddHours(9).LocalToUtc(),
        _ => null
    };

    public static SnoozeReminderRequestDto ToSnoozeReminderRequestDto(DateTime dueAtUtc) => new() { DueAt = dueAtUtc };

    private static ReminderItemViewModel ToReminderItemViewModel(this ReminderDto reminder, DateTime nowUtc)
    {
        var done = reminder.Status == "Done";
        return new ReminderItemViewModel
        {
            Id = reminder.Id,
            Text = reminder.Text,
            WhenText = done ? $"Kom {(reminder.LastFiredAt ?? reminder.DueAt).ToReminderDisplay(nowUtc)}" : Capitalize(reminder.DueAt.ToReminderDisplay(nowUtc)),
            RecurrenceText = reminder.Recurrence == "None" ? null : Recurrences.FirstOrDefault(x => x.Value == reminder.Recurrence).Name,
            FromAssistant = reminder.Source == "Assistant",
            IsDone = done
        };
    }

    private static string Capitalize(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];
}
