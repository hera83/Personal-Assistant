using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using api.Data.Models;
using api.Repositories.CalendarEvents;
using api.Repositories.CalendarEvents.Dtos;
using api.Repositories.CalendarEvents.Interfaces;
using api.Tools.CalendarEventDeleting.Dtos;
using api.Tools.CalendarReading;
using Microsoft.Extensions.AI;

namespace api.Tools.CalendarEventDeleting;

/// <summary>
/// Slet aftale (step 21): sletter en aftale, eller med en dato kun den forekomst af en gentaget aftale (aflysning). Bekræftelseskortet slår
/// aftalen op (DescribeCallAsync), så brugeren ser, hvad der slettes. Spørger som standard.
/// </summary>
public class CalendarEventDeletingTool(ICalendarEventRepository calendar, TimeProvider time) : ITool
{
    public const string Title = "Slet aftale";
    public const string ToolName = "calendar_delete";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Sletter en aftale i din kalender eller aflyser én gang af en aftale, der gentages.";
    public ToolEffect Effect => ToolEffect.Change;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(DeleteEventAsync, "delete_event",
            "Deletes an event by its eventId from list_events. For a recurring event, give date (YYYY-MM-DD, the date of the occurrence in list_events) " +
            "to cancel only that occurrence. Without date the whole event with all occurrences is deleted. " +
            "The user approves it on a confirmation card when you call this function.")
    ];

    public string? DescribeCall(string function, JsonElement arguments) => "Slet en aftale";

    public async ValueTask<string?> DescribeCallAsync(string function, JsonElement arguments, ToolContext context, CancellationToken cancellationToken)
    {
        var id = CalendarToolTexts.Id(CalendarToolTexts.Text(arguments, "eventId"));
        var found = id is null ? null : await calendar.GetByIdAsync(context.UserId, id.Value, cancellationToken);
        if (found is null)
        {
            return "Slet en aftale, der ikke findes";
        }

        var zone = time.LocalTimeZone;
        if (CalendarToolTexts.TryParseDate(CalendarToolTexts.Text(arguments, "date"), out var date) && found.Recurrence != CalendarRecurrence.None)
        {
            return $"Aflys aftalen »{found.Title}« {date.ToString("dddd d. MMMM", CultureInfo.GetCultureInfo("da-DK"))} (kun den dag)";
        }

        var recurrence = CalendarToolTexts.RecurrenceText(found.Recurrence, found.RecurrenceUntil);
        return recurrence.Length == 0
            ? $"Slet aftalen »{found.Title}« {CalendarToolTexts.When(found, zone)}"
            : $"Slet aftalen »{found.Title}« ({recurrence}, første gang {CalendarToolTexts.When(found, zone)}) med alle gange";
    }

    private async Task<DeletedCalendarEventDto> DeleteEventAsync(
        AIFunctionArguments arguments,
        [Description("The eventId from list_events.")] string eventId,
        [Description("Only for a recurring event: the date YYYY-MM-DD of the one occurrence to cancel. Optional.")] string? date = null,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var id = CalendarToolTexts.Id(eventId) ?? throw new ToolException("eventId skal være et id fra list_events.");
        var found = await calendar.GetByIdAsync(context.UserId, id, cancellationToken) ??
                    throw new ToolException("Aftalen findes ikke. Find den med list_events.");
        if (!string.IsNullOrWhiteSpace(date))
        {
            var day = CalendarToolTexts.DateOrDefault(date, "date", default);
            if (found.Recurrence != CalendarRecurrence.None)
            {
                return await calendar.CancelOccurrenceAsync(context.UserId, id, day, cancellationToken) switch
                {
                    CancelOccurrenceResult.Cancelled => new DeletedCalendarEventDto
                    {
                        Title = found.Title,
                        Deleted = "occurrence",
                        CancelledDate = day.ToString(CalendarToolTexts.DateFormat, CultureInfo.InvariantCulture)
                    },
                    CancelOccurrenceResult.NotFound => throw new ToolException("Aftalen findes ikke. Find den med list_events."),
                    _ => throw new ToolException("Aftalen er ikke den dag. Brug datoen fra list_events.")
                };
            }

            // En aftale, der ikke gentages, slettes, når datoen er dens dag, som bekræftelseskortet siger.
            if (!CalendarSchedule.HasOccurrenceOn(found, day, time.LocalTimeZone))
            {
                throw new ToolException("Aftalen er ikke den dag. Brug datoen fra list_events, eller slet den uden date.");
            }
        }

        return await calendar.DeleteAsync(context.UserId, id, cancellationToken)
            ? new DeletedCalendarEventDto { Title = found.Title, Deleted = "event" }
            : throw new ToolException("Aftalen findes ikke. Find den med list_events.");
    }
}
