using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using api.Data.Models;
using api.Extensions;
using api.Repositories.CalendarEvents.Interfaces;
using api.Tools.CalendarReading.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.CalendarReading;

/// <summary>Vis aftaler (step 21): brugerens aftaler på en dag eller i en periode i dansk tid, én linje pr. forekomst. Læser kun.</summary>
public class CalendarReadingTool(ICalendarEventRepository calendar, TimeProvider time) : ITool
{
    public const string Title = "Vis aftaler";
    public const string ToolName = "calendar_list";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Viser dine aftaler i kalenderen på en dag eller i en periode.";
    public ToolEffect Effect => ToolEffect.Read;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(ListEventsAsync, "list_events",
            "Lists the user's calendar events from fromDate to toDate (Danish dates YYYY-MM-DD, both included, at most 100 days). " +
            "Without dates it lists today. Times are Danish local time. A recurring event appears once per occurrence with the same eventId. " +
            "Use the date tool to find the dates of words like \"tomorrow\" or \"next week\".")
    ];

    public string? DescribeCall(string function, JsonElement arguments) => null;

    private async Task<CalendarEventListDto> ListEventsAsync(
        AIFunctionArguments arguments,
        [Description("The first date as YYYY-MM-DD. Default today.")] string? fromDate = null,
        [Description("The last date as YYYY-MM-DD, included. Default the same as fromDate.")] string? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var zone = time.LocalTimeZone;
        var from = CalendarToolTexts.DateOrDefault(fromDate, "fromDate", CalendarToolTexts.Today(time));
        var to = CalendarToolTexts.DateOrDefault(toDate, "toDate", from);
        if (to < from)
        {
            throw new ToolException("toDate må ikke være før fromDate.");
        }

        if (to.DayNumber - from.DayNumber + 1 > CalendarEventLimits.MaxRangeDays)
        {
            throw new ToolException($"Perioden må højst være {CalendarEventLimits.MaxRangeDays} dage.");
        }

        var occurrences = await calendar.GetOccurrencesAsync(context.UserId, TimeZoneHelper.StartOfDayUtc(from, zone),
            TimeZoneHelper.StartOfDayUtc(to.AddDays(1), zone), cancellationToken);
        return new CalendarEventListDto
        {
            FromDate = from.ToString(CalendarToolTexts.DateFormat, CultureInfo.InvariantCulture),
            ToDate = to.ToString(CalendarToolTexts.DateFormat, CultureInfo.InvariantCulture),
            Count = occurrences.Count,
            Events = occurrences.Take(CalendarToolTexts.MaxEvents).Select(x => CalendarToolTexts.ToItem(x, zone)).ToList(),
            Note = occurrences.Count > CalendarToolTexts.MaxEvents
                ? $"Kun de første {CalendarToolTexts.MaxEvents} aftaler er med. Spørg efter en kortere periode."
                : occurrences.Count == 0 ? "Ingen aftaler i perioden." : null
        };
    }
}
