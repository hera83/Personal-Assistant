using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using api.Extensions;
using api.Repositories.CalendarEvents;
using api.Repositories.CalendarEvents.Interfaces;
using api.Tools.CalendarReading;
using api.Tools.FreeTimeFinding.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.FreeTimeFinding;

/// <summary>
/// Find ledig tid (step 21): ledige perioder af en given længde mellem aftalerne inden for arbejdstiden (dansk tid), som standard i hverdagene
/// de næste 7 dage. Heldagsaftaler optager ikke tid, som i de fleste kalendere. Læser kun.
/// </summary>
public class FreeTimeFindingTool(ICalendarEventRepository calendar, TimeProvider time) : ITool
{
    public const string Title = "Find ledig tid";
    public const string ToolName = "calendar_free_time";

    /// <summary>Den længste periode, der søges i.</summary>
    public const int MaxDays = 31;

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Finder ledig tid i din kalender, fx en time i næste uge.";
    public ToolEffect Effect => ToolEffect.Read;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(FindFreeTimeAsync, "find_free_time",
            "Finds free time of at least durationMinutes in the user's calendar between dayStart and dayEnd (Danish local time HH:mm, default 08:00-16:00) " +
            "on each day from fromDate to toDate (YYYY-MM-DD, default the next 7 days from today, at most 31 days). Weekends are skipped unless " +
            "includeWeekends is true. Never in the past. All-day events do not block time.")
    ];

    public string? DescribeCall(string function, JsonElement arguments) => null;

    private async Task<FreeTimeDto> FindFreeTimeAsync(
        AIFunctionArguments arguments,
        [Description("The length of the free time in minutes, e.g. 60.")] int durationMinutes,
        [Description("The first date as YYYY-MM-DD. Default today.")] string? fromDate = null,
        [Description("The last date as YYYY-MM-DD, included. Default 6 days after fromDate.")] string? toDate = null,
        [Description("The start of the day as HH:mm. Default 08:00.")] string? dayStart = null,
        [Description("The end of the day as HH:mm. Default 16:00.")] string? dayEnd = null,
        [Description("Also look on Saturdays and Sundays. Default false.")] bool includeWeekends = false,
        [Description("At most this many periods, 1-20. Default 5.")] int maxResults = 5,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var zone = time.LocalTimeZone;
        if (durationMinutes is < 5 or > 24 * 60)
        {
            throw new ToolException("durationMinutes skal være mellem 5 og 1440.");
        }

        var from = CalendarToolTexts.DateOrDefault(fromDate, "fromDate", CalendarToolTexts.Today(time));
        var to = CalendarToolTexts.DateOrDefault(toDate, "toDate", from.AddDays(6));
        if (to < from)
        {
            throw new ToolException("toDate må ikke være før fromDate.");
        }

        if (to.DayNumber - from.DayNumber + 1 > MaxDays)
        {
            throw new ToolException($"Perioden må højst være {MaxDays} dage.");
        }

        var start = Time(dayStart, "dayStart", new TimeOnly(8, 0));
        var end = Time(dayEnd, "dayEnd", new TimeOnly(16, 0));
        if (end <= start)
        {
            throw new ToolException("dayEnd skal være efter dayStart.");
        }

        var occurrences = await calendar.GetOccurrencesAsync(context.UserId, TimeZoneHelper.StartOfDayUtc(from, zone),
            TimeZoneHelper.StartOfDayUtc(to.AddDays(1), zone), cancellationToken);
        var busy = occurrences.Where(x => !x.IsAllDay).Select(x => (Start: x.StartsAt, End: x.EndsAt));
        var notBefore = CalendarFreeTime.RoundUpToQuarter(time.GetUtcNow().UtcDateTime);
        var slots = CalendarFreeTime.Find(busy, from, to, start, end, TimeSpan.FromMinutes(durationMinutes), includeWeekends, notBefore, zone,
            Math.Clamp(maxResults, 1, 20));
        return new FreeTimeDto
        {
            DurationMinutes = durationMinutes,
            Slots = slots.Select(x =>
            {
                var localStart = TimeZoneHelper.ToLocal(x.StartsAt, zone);
                var localEnd = TimeZoneHelper.ToLocal(x.EndsAt, zone);
                return new FreeSlotItemDto
                {
                    Date = DateOnly.FromDateTime(localStart).ToString(CalendarToolTexts.DateFormat, CultureInfo.InvariantCulture),
                    Weekday = CalendarToolTexts.Weekday(DateOnly.FromDateTime(localStart)),
                    Start = localStart.ToString(CalendarToolTexts.TimeFormat, CultureInfo.InvariantCulture),
                    End = localEnd.ToString(CalendarToolTexts.TimeFormat, CultureInfo.InvariantCulture),
                    Minutes = (int)(x.EndsAt - x.StartsAt).TotalMinutes
                };
            }).ToList(),
            Note = slots.Count == 0 ? "Ingen ledig tid af den længde i perioden." : null
        };
    }

    private static TimeOnly Time(string? value, string name, TimeOnly fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }

        return CalendarToolTexts.TryParseTime(value, out var parsed) ? parsed : throw new ToolException($"{name} skal være et klokkeslæt som HH:mm, fx 09:00.");
    }
}
