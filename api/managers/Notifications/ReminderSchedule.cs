using api.Data.Models;
using api.Extensions;

namespace api.Managers.Notifications;

/// <summary>
/// Tidspunkterne for påmindelser i dansk tid (ren hjælper, step 19). Tiden gemmes i UTC, men en påmindelse hver dag kl. 9 skal komme kl. 9 i
/// dansk tid hele året, også når uret stilles om. Bruges af jobbet (næste gang) og af værktøjerne (tidspunkter i dansk tid).
/// </summary>
public static class ReminderSchedule
{
    /// <summary>Så mange gange tjekkes frem, før Next giver op. Rigeligt til flere års pause.</summary>
    private const int MaxSteps = 5000;

    public static DateTime ToLocal(DateTime utc, TimeZoneInfo zone) => TimeZoneHelper.ToLocal(utc, zone);

    /// <summary>
    /// Et tidspunkt i dansk tid som UTC. Et tidspunkt, der ikke findes, fordi uret stilles frem, flyttes frem med springet (02.30 bliver 03.30),
    /// og et tidspunkt, der findes to gange, fordi uret stilles tilbage, er det første (sommertid).
    /// </summary>
    public static DateTime ToUtc(DateTime local, TimeZoneInfo zone) => TimeZoneHelper.ToUtc(local, zone);

    /// <summary>
    /// Næste gang efter afterUtc for en påmindelse, der gentages: samme klokkeslæt i dansk tid som første gang (startsAtUtc) hver dag, hver uge
    /// eller hver måned (samme dag i måneden, eller den sidste dag i en kortere måned). Gange, der er gået, springes over, så en påmindelse kun
    /// kommer én gang efter en pause (fx mens api var stoppet). null for en påmindelse, der ikke gentages.
    /// </summary>
    public static DateTime? Next(DateTime startsAtUtc, ReminderRecurrence recurrence, DateTime afterUtc, TimeZoneInfo zone)
    {
        if (recurrence == ReminderRecurrence.None)
        {
            return null;
        }

        var start = ToLocal(startsAtUtc, zone);
        var after = ToLocal(afterUtc, zone);
        var estimate = recurrence switch
        {
            ReminderRecurrence.Daily => (after.Date - start.Date).Days,
            ReminderRecurrence.Weekly => (after.Date - start.Date).Days / 7,
            _ => (after.Year - start.Year) * 12 + after.Month - start.Month
        };

        var first = Math.Max(1, estimate - 1);
        for (var n = first; n < first + MaxSteps; n++)
        {
            var next = ToUtc(Occurrence(start, recurrence, n), zone);
            if (next > afterUtc)
            {
                return next;
            }
        }

        throw new InvalidOperationException("Næste gang for påmindelsen kunne ikke findes.");
    }

    private static DateTime Occurrence(DateTime start, ReminderRecurrence recurrence, int n) => recurrence switch
    {
        ReminderRecurrence.Daily => start.AddDays(n),
        ReminderRecurrence.Weekly => start.AddDays(7 * n),
        _ => start.AddMonths(n)
    };
}
