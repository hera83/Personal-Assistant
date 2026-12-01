using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using api.Data.Models;
using api.Repositories.CalendarEvents.Dtos;
using api.Repositories.CalendarEvents.Interfaces;
using api.Tools.CalendarEventCreating;
using api.Tools.CalendarReading;
using api.Tools.CalendarReading.Dtos;
using api.Tools.ReminderCreating;
using Microsoft.Extensions.AI;

namespace api.Tools.CalendarEventUpdating;

/// <summary>
/// Ret aftale (step 21): retter eller flytter en aftale. Kun de felter, modellen giver, ændres, og en flyttet aftale beholder sin længde.
/// Rettelsen gælder hele serien af en gentaget aftale. Bekræftelseskortet slår aftalen op (DescribeCallAsync). Spørger som standard.
/// </summary>
public class CalendarEventUpdatingTool(ICalendarEventRepository calendar, TimeProvider time) : ITool
{
    public const string Title = "Ret aftale";
    public const string ToolName = "calendar_update";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Retter eller flytter en aftale i din kalender.";
    public ToolEffect Effect => ToolEffect.Change;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(UpdateEventAsync, "update_event",
            "Changes or moves an event by its eventId from list_events. Only the fields you give change, and a moved event keeps its length unless " +
            "you give end or durationMinutes. Times are Danish local time (YYYY-MM-DDTHH:mm, or YYYY-MM-DD for all-day). A change applies to every " +
            "occurrence of a recurring event: to move only one occurrence, cancel it with delete_event and its date and create a new event. " +
            "Give an empty text to clear location, description or recurrenceUntil. The user approves the change on a confirmation card when you call this function.")
    ];

    public string? DescribeCall(string function, JsonElement arguments) => "Ret en aftale";

    public async ValueTask<string?> DescribeCallAsync(string function, JsonElement arguments, ToolContext context, CancellationToken cancellationToken)
    {
        var id = CalendarToolTexts.Id(CalendarToolTexts.Text(arguments, "eventId"));
        var found = id is null ? null : await calendar.GetByIdAsync(context.UserId, id.Value, cancellationToken);
        if (found is null)
        {
            return "Ret en aftale, der ikke findes";
        }

        var zone = time.LocalTimeZone;
        var changes = new List<string>();
        var start = CalendarToolTexts.Text(arguments, "start");
        var end = CalendarToolTexts.Text(arguments, "end");
        var duration = CalendarToolTexts.Number(arguments, "durationMinutes");
        var text = $"Ret aftalen »{found.Title}« ({CalendarToolTexts.When(found, zone)})";
        if (!string.IsNullOrWhiteSpace(start) || !string.IsNullOrWhiteSpace(end) || duration is not null)
        {
            try
            {
                var moved = Apply(found, arguments, zone);
                text = $"Flyt aftalen »{found.Title}« fra {CalendarToolTexts.When(found, zone)} til {CalendarToolTexts.When(moved, zone)}";
            }
            catch (ToolException)
            {
                // Kaldet fejler med en besked til modellen. Kortet viser bare, hvad der bedes om.
                text += $", ny tid: {CalendarEventCreatingTool.DescribeTimes(start, end, duration)}";
            }
        }

        if (CalendarToolTexts.Text(arguments, "title") is { } title && title.Trim().Length > 0 && title.Trim() != found.Title)
        {
            changes.Add($"ny titel »{title.Trim()}«");
        }

        if (CalendarToolTexts.Text(arguments, "location") is { } location)
        {
            changes.Add(location.Trim().Length == 0 ? "intet sted" : $"sted: {location.Trim()}");
        }

        if (CalendarToolTexts.Text(arguments, "description") is not null)
        {
            changes.Add("ny beskrivelse");
        }

        if (CalendarToolTexts.Text(arguments, "recurrence") is { } recurrence)
        {
            var parsed = recurrence.Trim().ToLowerInvariant() switch
            {
                "daily" => CalendarRecurrence.Daily,
                "weekly" => CalendarRecurrence.Weekly,
                "monthly" => CalendarRecurrence.Monthly,
                "yearly" => CalendarRecurrence.Yearly,
                _ => CalendarRecurrence.None
            };
            changes.Add(parsed == CalendarRecurrence.None ? "gentages ikke" : CalendarToolTexts.RecurrenceText(parsed, null));
        }

        if (CalendarToolTexts.Number(arguments, "reminderMinutes") is { } reminder)
        {
            changes.Add(CalendarToolTexts.ReminderText(CalendarToolTexts.Reminder(reminder)));
        }

        if (found.Recurrence != CalendarRecurrence.None)
        {
            changes.Add("gælder alle gange");
        }

        return changes.Count == 0 ? text : $"{text}: {string.Join(", ", changes)}";
    }

    private async Task<CalendarEventResultDto> UpdateEventAsync(
        AIFunctionArguments arguments,
        [Description("The eventId from list_events.")] string eventId,
        [Description("A new title. Optional.")] string? title = null,
        [Description("A new Danish local start as YYYY-MM-DDTHH:mm, or a date YYYY-MM-DD for an all-day event. Optional.")] string? start = null,
        [Description("A new Danish local end, or the last date of an all-day event. Optional.")] string? end = null,
        [Description("A new length in minutes. Optional.")] int? durationMinutes = null,
        [Description("A new place. Optional, empty clears it.")] string? location = null,
        [Description("New notes. Optional, empty clears them.")] string? description = null,
        [Description("none, daily, weekly, monthly or yearly. Optional.")] string? recurrence = null,
        [Description("The last date YYYY-MM-DD a recurring event may happen. Optional, empty clears it.")] string? recurrenceUntil = null,
        [Description("Minutes before the start for a reminder, 0-10080, or -1 for none. Optional.")] int? reminderMinutes = null,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var zone = time.LocalTimeZone;
        var id = CalendarToolTexts.Id(eventId) ?? throw new ToolException("eventId skal være et id fra list_events.");
        var found = await calendar.GetByIdAsync(context.UserId, id, cancellationToken) ??
                    throw new ToolException("Aftalen findes ikke. Find den med list_events.");
        var dto = Copy(found);
        var timesChanged = !string.IsNullOrWhiteSpace(start) || !string.IsNullOrWhiteSpace(end) || durationMinutes is not null;
        if (timesChanged)
        {
            ApplyTimes(dto, found, start, end, durationMinutes, zone);
        }

        if (title is not null)
        {
            dto.Title = title.Trim();
        }

        if (location is not null)
        {
            dto.Location = location;
        }

        if (description is not null)
        {
            dto.Description = description;
        }

        if (recurrence is not null)
        {
            dto.Recurrence = CalendarToolTexts.ParseRecurrence(recurrence);
        }

        if (recurrenceUntil is not null)
        {
            dto.RecurrenceUntil = string.IsNullOrWhiteSpace(recurrenceUntil) ? null : CalendarToolTexts.DateOrDefault(recurrenceUntil, "recurrenceUntil", default);
        }

        if (reminderMinutes is { } minutes && !dto.IsAllDay)
        {
            dto.ReminderMinutes = CalendarToolTexts.Reminder(minutes);
        }

        if (!dto.IsAllDay && found.IsAllDay && reminderMinutes is null)
        {
            // En heldagsaftale, der får et klokkeslæt, får standardpåmindelsen.
            dto.ReminderMinutes = CalendarEventLimits.DefaultReminderMinutes;
        }

        CalendarToolTexts.Validate(dto, zone);
        if (timesChanged)
        {
            CalendarToolTexts.EnsureNotPast(dto, time);
        }

        var updated = await calendar.UpdateAsync(context.UserId, id, dto, cancellationToken) ??
                      throw new ToolException("Aftalen findes ikke. Find den med list_events.");
        return CalendarToolTexts.ToResult(updated, zone);
    }

    /// <summary>Aftalen med den nye tid, som modellen beder om (til bekræftelseskortet).</summary>
    private static UpdateCalendarEventDto Apply(CalendarEventDto found, JsonElement arguments, TimeZoneInfo zone)
    {
        var dto = Copy(found);
        ApplyTimes(dto, found, CalendarToolTexts.Text(arguments, "start"), CalendarToolTexts.Text(arguments, "end"),
            CalendarToolTexts.Number(arguments, "durationMinutes"), zone);
        return dto;
    }

    /// <summary>Den nye tid: uden ny slutning beholder aftalen sin længde. Kun en ny slutning eller længde flytter ikke starten.</summary>
    private static void ApplyTimes(UpdateCalendarEventDto dto, CalendarEventDto found, string? start, string? end, int? durationMinutes, TimeZoneInfo zone)
    {
        var minutes = found.IsAllDay ? CalendarToolTexts.DefaultDurationMinutes : (int)(found.EndsAt!.Value - found.StartsAt!.Value).TotalMinutes;
        var days = found.IsAllDay ? found.EndDate!.Value.DayNumber - found.StartDate!.Value.DayNumber + 1 : 1;
        if (string.IsNullOrWhiteSpace(start))
        {
            // Starten er den, aftalen har, i samme format.
            start = found.IsAllDay
                ? found.StartDate!.Value.ToString(CalendarToolTexts.DateFormat, CultureInfo.InvariantCulture)
                : ReminderToolTexts.Local(found.StartsAt!.Value, zone);
        }

        CalendarToolTexts.ApplyTimes(dto, start, end, durationMinutes, minutes, days, zone);
    }

    private static UpdateCalendarEventDto Copy(CalendarEventDto found) => new()
    {
        Title = found.Title,
        Description = found.Description,
        Location = found.Location,
        IsAllDay = found.IsAllDay,
        StartsAt = found.StartsAt,
        EndsAt = found.EndsAt,
        StartDate = found.StartDate,
        EndDate = found.EndDate,
        Recurrence = found.Recurrence,
        RecurrenceUntil = found.RecurrenceUntil,
        ReminderMinutes = found.ReminderMinutes
    };
}
