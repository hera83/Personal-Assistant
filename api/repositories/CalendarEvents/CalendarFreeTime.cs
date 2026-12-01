using api.Extensions;
using api.Repositories.CalendarEvents.Dtos;

namespace api.Repositories.CalendarEvents;

/// <summary>Ledig tid i kalenderen (ren hjælper, step 21): perioderne mellem aftalerne inden for arbejdstiden hver dag.</summary>
public static class CalendarFreeTime
{
    /// <summary>
    /// Ledige perioder på mindst minimum mellem dayStart og dayEnd (dansk tid) hver dag fra fromDate til toDate (med) uden for de optagede
    /// perioder (busy, UTC) og ikke før notBeforeUtc. Weekender springes over, medmindre includeWeekends. Højst max perioder, tidligste først.
    /// </summary>
    public static List<FreeSlotDto> Find(IEnumerable<(DateTime Start, DateTime End)> busy, DateOnly fromDate, DateOnly toDate, TimeOnly dayStart,
        TimeOnly dayEnd, TimeSpan minimum, bool includeWeekends, DateTime notBeforeUtc, TimeZoneInfo zone, int max)
    {
        var blocks = busy.Where(x => x.End > x.Start).OrderBy(x => x.Start).ToList();
        var result = new List<FreeSlotDto>();
        for (var date = fromDate; date <= toDate && result.Count < max; date = date.AddDays(1))
        {
            if (!includeWeekends && date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                continue;
            }

            var windowEnd = TimeZoneHelper.ToUtc(date.ToDateTime(dayEnd), zone);
            var cursor = TimeZoneHelper.ToUtc(date.ToDateTime(dayStart), zone);
            if (cursor < notBeforeUtc)
            {
                cursor = notBeforeUtc;
            }

            // Aftalerne er sorteret efter start, så hullet før hver aftale, der slutter efter cursor, er ledigt.
            foreach (var block in blocks)
            {
                if (block.Start >= windowEnd)
                {
                    break;
                }

                if (block.End <= cursor)
                {
                    continue;
                }

                if (block.Start - cursor >= minimum)
                {
                    result.Add(new FreeSlotDto { StartsAt = cursor, EndsAt = block.Start });
                }

                cursor = block.End;
            }

            if (windowEnd - cursor >= minimum)
            {
                result.Add(new FreeSlotDto { StartsAt = cursor, EndsAt = windowEnd });
            }
        }

        return result.Take(max).ToList();
    }

    /// <summary>Tidspunktet rundet op til næste kvarter, så forslagene begynder på et pænt klokkeslæt.</summary>
    public static DateTime RoundUpToQuarter(DateTime utc)
    {
        var quarter = TimeSpan.FromMinutes(15).Ticks;
        var rounded = (utc.Ticks + quarter - 1) / quarter * quarter;
        return new DateTime(rounded, DateTimeKind.Utc);
    }
}
