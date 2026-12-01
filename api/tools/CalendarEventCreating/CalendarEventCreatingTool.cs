using System.ComponentModel;
using System.Text.Json;
using api.Data.Models;
using api.Repositories.CalendarEvents.Dtos;
using api.Repositories.CalendarEvents.Interfaces;
using api.Tools.CalendarReading;
using api.Tools.CalendarReading.Dtos;
using api.Tools.ReminderCreating;
using Microsoft.Extensions.AI;

namespace api.Tools.CalendarEventCreating;

/// <summary>
/// Opret aftale (step 21): en aftale i brugerens kalender på et tidspunkt i dansk tid eller hele dage, evt. gentaget, med en påmindelse
/// (standard 15 minutter før). Ændrer noget, så det spørger som standard (tools.md regel 8). Kilden er Assistant.
/// </summary>
public class CalendarEventCreatingTool(ICalendarEventRepository calendar, TimeProvider time) : ITool
{
    public const string Title = "Opret aftale";
    public const string ToolName = "calendar_create";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Opretter en aftale i din kalender, evt. gentaget, med en påmindelse før.";
    public ToolEffect Effect => ToolEffect.Change;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(CreateEventAsync, "create_event",
            "Creates an event in the user's calendar. start is Danish local time as YYYY-MM-DDTHH:mm, or a date YYYY-MM-DD for an all-day event. " +
            "Give end (same format) or durationMinutes (default 60). Use the date tool for days like \"Thursday\" or \"next week\". " +
            "recurrence is none, daily, weekly, monthly or yearly, and recurrenceUntil (YYYY-MM-DD) is the last date it may happen. " +
            "reminderMinutes is the reminder before the start (default 15, -1 for none). The user approves the event on a confirmation card when you call this function.")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        var title = CalendarToolTexts.Text(arguments, "title")?.Trim() ?? string.Empty;
        var start = CalendarToolTexts.Text(arguments, "start");
        var end = CalendarToolTexts.Text(arguments, "end");
        var duration = CalendarToolTexts.Number(arguments, "durationMinutes");
        var parts = new List<string> { $"Opret aftalen »{title}« {DescribeTimes(start, end, duration)}" };
        if (CalendarToolTexts.Text(arguments, "location") is { Length: > 0 } location)
        {
            parts.Add(location.Trim());
        }

        var recurrence = CalendarToolTexts.Text(arguments, "recurrence")?.Trim().ToLowerInvariant();
        var recurrenceText = recurrence switch
        {
            "daily" => CalendarToolTexts.RecurrenceText(CalendarRecurrence.Daily, Until(arguments)),
            "weekly" => CalendarToolTexts.RecurrenceText(CalendarRecurrence.Weekly, Until(arguments)),
            "monthly" => CalendarToolTexts.RecurrenceText(CalendarRecurrence.Monthly, Until(arguments)),
            "yearly" => CalendarToolTexts.RecurrenceText(CalendarRecurrence.Yearly, Until(arguments)),
            _ => string.Empty
        };
        if (recurrenceText.Length > 0)
        {
            parts.Add(recurrenceText);
        }

        if (!CalendarToolTexts.TryParseDate(start, out _))
        {
            parts.Add(CalendarToolTexts.ReminderText(CalendarToolTexts.Reminder(CalendarToolTexts.Number(arguments, "reminderMinutes") ??
                CalendarEventLimits.DefaultReminderMinutes)));
        }

        return string.Join(", ", parts);
    }

    /// <summary>Tidspunkterne fra modellens argumenter til bekræftelseskortet (dansk tid uden omregning).</summary>
    public static string DescribeTimes(string? start, string? end, int? durationMinutes)
    {
        if (ReminderToolTexts.TryParseLocal(start, out var localStart))
        {
            var localEnd = ReminderToolTexts.TryParseLocal(end, out var parsed)
                ? parsed
                : localStart.AddMinutes(durationMinutes is > 0 ? durationMinutes.Value : CalendarToolTexts.DefaultDurationMinutes);
            return CalendarToolTexts.When(false, localStart, localEnd, default, default);
        }

        if (CalendarToolTexts.TryParseDate(start, out var firstDay))
        {
            var lastDay = CalendarToolTexts.TryParseDate(end, out var parsed) ? parsed : firstDay;
            return CalendarToolTexts.When(true, default, default, firstDay, lastDay);
        }

        return start?.Trim() ?? string.Empty;
    }

    private static DateOnly? Until(JsonElement arguments) =>
        CalendarToolTexts.TryParseDate(CalendarToolTexts.Text(arguments, "recurrenceUntil"), out var until) ? until : null;

    private async Task<CalendarEventResultDto> CreateEventAsync(
        AIFunctionArguments arguments,
        [Description("The title, e.g. \"Møde med Peter\".")] string title,
        [Description("Danish local start as YYYY-MM-DDTHH:mm, or a date YYYY-MM-DD for an all-day event.")] string start,
        [Description("Danish local end as YYYY-MM-DDTHH:mm, or the last date YYYY-MM-DD of an all-day event. Optional.")] string? end = null,
        [Description("The length in minutes when end is not given. Default 60.")] int? durationMinutes = null,
        [Description("Where, optional.")] string? location = null,
        [Description("Notes, optional.")] string? description = null,
        [Description("none, daily, weekly, monthly or yearly. Default none.")] string? recurrence = null,
        [Description("The last date YYYY-MM-DD a recurring event may happen. Optional.")] string? recurrenceUntil = null,
        [Description("Minutes before the start for a reminder, 0-10080. Default 15. -1 for no reminder.")] int reminderMinutes = CalendarEventLimits.DefaultReminderMinutes,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var zone = time.LocalTimeZone;
        var dto = new CreateCalendarEventDto
        {
            Title = title?.Trim() ?? string.Empty,
            Location = location,
            Description = description,
            Recurrence = CalendarToolTexts.ParseRecurrence(recurrence),
            ReminderMinutes = CalendarToolTexts.Reminder(reminderMinutes),
            Source = CalendarEventSource.Assistant
        };
        CalendarToolTexts.ApplyTimes(dto, start, end, durationMinutes, CalendarToolTexts.DefaultDurationMinutes, 1, zone);
        dto.RecurrenceUntil = dto.Recurrence == CalendarRecurrence.None || string.IsNullOrWhiteSpace(recurrenceUntil)
            ? null
            : CalendarToolTexts.DateOrDefault(recurrenceUntil, "recurrenceUntil", default);
        CalendarToolTexts.Validate(dto, zone);
        CalendarToolTexts.EnsureNotPast(dto, time);
        var created = await calendar.CreateAsync(context.UserId, dto, cancellationToken);
        return CalendarToolTexts.ToResult(created, zone);
    }
}
