using api.Data.Models;
using api.Extensions;
using api.Repositories.CalendarEvents.Dtos;

namespace api.Repositories.CalendarEvents;

/// <summary>
/// Forekomsterne af aftaler (ren hjælper, step 21). Tiderne gemmes i UTC, men gentagelser regnes i dansk tid (zone), så en ugentlig aftale kl. 9
/// ligger kl. 9 både før og efter skift til sommertid. En månedlig aftale den 31. ligger på den sidste dag i kortere måneder, og en årlig aftale
/// den 29. februar ligger den 28. i år uden skuddag. Hver forekomst regnes fra første gang, så datoen ikke glider. Aflyste datoer springes over.
/// </summary>
public static class CalendarSchedule
{
    /// <summary>Så mange forekomster tælles højst pr. aftale i én periode.</summary>
    public const int MaxOccurrences = 5000;

    /// <summary>
    /// Perioden (UTC), aftalen kan ligge i: fra første gang til slutningen af sidste gang, eller null for en gentagelse uden slut.
    /// Til opslag i databasen (RangeStart og RangeEnd).
    /// </summary>
    public static (DateTime Start, DateTime? End) Range(CalendarEventFieldsDto series, TimeZoneInfo zone)
    {
        var (start, end) = Times(series, 0, zone);
        if (series.Recurrence == CalendarRecurrence.None)
        {
            return (start, end);
        }

        if (series.RecurrenceUntil is not { } until)
        {
            return (start, null);
        }

        // Den sidste gang begynder senest på slutdatoen og varer som den første, plus en time for skift til og fra sommertid.
        return (start, TimeZoneHelper.StartOfDayUtc(until.AddDays(1), zone) + (end - start) + TimeSpan.FromHours(1));
    }

    /// <summary>Forekomsterne, der overlapper perioden fra fromUtc til toUtc, efter start. Aflyste forekomster er ikke med.</summary>
    public static List<CalendarOccurrenceDto> Occurrences(CalendarEventDto series, DateTime fromUtc, DateTime toUtc, TimeZoneInfo zone)
    {
        var cancelled = series.CancelledDates.ToHashSet();
        return Enumerate(series, fromUtc, toUtc, zone)
            .Where(x => series.Recurrence == CalendarRecurrence.None || !cancelled.Contains(x.Date))
            .Select(x => Occurrence(series, x.Date, x.Start, x.End, zone))
            .ToList();
    }

    /// <summary>Begynder en forekomst af aftalen på datoen (dansk tid), aflyst eller ej?</summary>
    public static bool HasOccurrenceOn(CalendarEventFieldsDto series, DateOnly date, TimeZoneInfo zone) =>
        Enumerate(series, TimeZoneHelper.StartOfDayUtc(date, zone), TimeZoneHelper.StartOfDayUtc(date.AddDays(1), zone), zone).Any(x => x.Date == date);

    /// <summary>Dagen, aftalen begynder første gang (dansk tid).</summary>
    public static DateOnly FirstDate(CalendarEventFieldsDto series, TimeZoneInfo zone) => Date(series, 0, zone);

    private static IEnumerable<(DateOnly Date, DateTime Start, DateTime End)> Enumerate(CalendarEventFieldsDto series, DateTime fromUtc, DateTime toUtc,
        TimeZoneInfo zone)
    {
        if (series.Recurrence == CalendarRecurrence.None)
        {
            var (start, end) = Times(series, 0, zone);
            if (start < toUtc && end > fromUtc)
            {
                yield return (Date(series, 0, zone), start, end);
            }

            yield break;
        }

        var n = FirstIndex(series, fromUtc, zone);
        for (var steps = 0; steps < MaxOccurrences; steps++, n++)
        {
            var date = Date(series, n, zone);
            if (series.RecurrenceUntil is { } until && date > until)
            {
                yield break;
            }

            var (start, end) = Times(series, n, zone);
            if (start >= toUtc)
            {
                yield break;
            }

            if (end > fromUtc)
            {
                yield return (date, start, end);
            }
        }
    }

    /// <summary>Et sted at begynde at tælle lidt før fromUtc, så en forekomst, der begyndte før perioden og stadig varer, kommer med.</summary>
    private static int FirstIndex(CalendarEventFieldsDto series, DateTime fromUtc, TimeZoneInfo zone)
    {
        var first = Date(series, 0, zone);
        var (start, end) = Times(series, 0, zone);
        var lookBackDays = (int)Math.Ceiling((end - start).TotalDays) + 1;
        var from = DateOnly.FromDateTime(TimeZoneHelper.ToLocal(fromUtc, zone)).AddDays(-lookBackDays);
        var days = from.DayNumber - first.DayNumber;
        if (days <= 0)
        {
            return 0;
        }

        return series.Recurrence switch
        {
            CalendarRecurrence.Daily => days,
            CalendarRecurrence.Weekly => days / 7,
            CalendarRecurrence.Monthly => Math.Max(0, (from.Year - first.Year) * 12 + from.Month - first.Month - 1),
            CalendarRecurrence.Yearly => Math.Max(0, from.Year - first.Year - 1),
            _ => 0
        };
    }

    private static DateOnly Date(CalendarEventFieldsDto series, int n, TimeZoneInfo zone) => series.IsAllDay
        ? Shift(series.StartDate!.Value, series.Recurrence, n)
        : DateOnly.FromDateTime(Shift(TimeZoneHelper.ToLocal(series.StartsAt!.Value, zone), series.Recurrence, n));

    /// <summary>Start og slut (UTC) for forekomst nummer n. Første gang er de gemte tider, så et tidspunkt, der findes to gange, ikke flytter.</summary>
    private static (DateTime Start, DateTime End) Times(CalendarEventFieldsDto series, int n, TimeZoneInfo zone)
    {
        if (series.IsAllDay)
        {
            var first = series.StartDate!.Value;
            var days = series.EndDate!.Value.DayNumber - first.DayNumber + 1;
            var date = Shift(first, series.Recurrence, n);
            return (TimeZoneHelper.StartOfDayUtc(date, zone), TimeZoneHelper.StartOfDayUtc(date.AddDays(days), zone));
        }

        if (n == 0)
        {
            return (series.StartsAt!.Value, series.EndsAt!.Value);
        }

        var localStart = TimeZoneHelper.ToLocal(series.StartsAt!.Value, zone);
        var length = TimeZoneHelper.ToLocal(series.EndsAt!.Value, zone) - localStart;
        var start = Shift(localStart, series.Recurrence, n);
        var utcStart = TimeZoneHelper.ToUtc(start, zone);
        var utcEnd = TimeZoneHelper.ToUtc(start + length, zone);

        // Ligger forekomsten i den time, uret stilles frem, kan start og slut blive samme tidspunkt. Så beholder den sin længde.
        return (utcStart, utcEnd > utcStart ? utcEnd : utcStart + (series.EndsAt.Value - series.StartsAt.Value));
    }

    private static DateTime Shift(DateTime local, CalendarRecurrence recurrence, int n) => recurrence switch
    {
        CalendarRecurrence.Daily => local.AddDays(n),
        CalendarRecurrence.Weekly => local.AddDays(7 * n),
        CalendarRecurrence.Monthly => local.AddMonths(n),
        CalendarRecurrence.Yearly => local.AddYears(n),
        _ => local
    };

    private static DateOnly Shift(DateOnly date, CalendarRecurrence recurrence, int n) => recurrence switch
    {
        CalendarRecurrence.Daily => date.AddDays(n),
        CalendarRecurrence.Weekly => date.AddDays(7 * n),
        CalendarRecurrence.Monthly => date.AddMonths(n),
        CalendarRecurrence.Yearly => date.AddYears(n),
        _ => date
    };

    private static CalendarOccurrenceDto Occurrence(CalendarEventDto series, DateOnly date, DateTime start, DateTime end, TimeZoneInfo zone) => new()
    {
        EventId = series.Id,
        UserId = series.UserId,
        Title = series.Title,
        Description = series.Description,
        Location = series.Location,
        IsAllDay = series.IsAllDay,
        StartsAt = start,
        EndsAt = end,
        Date = date,
        LastDate = series.IsAllDay
            ? DateOnly.FromDateTime(TimeZoneHelper.ToLocal(end, zone)).AddDays(-1)
            : DateOnly.FromDateTime(TimeZoneHelper.ToLocal(end.AddTicks(-1), zone)),
        Recurrence = series.Recurrence,
        ReminderMinutes = series.ReminderMinutes,
        Source = series.Source
    };
}
