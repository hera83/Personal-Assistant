using System.Globalization;
using System.Text.RegularExpressions;
using api.Data.Models;
using api.Extensions;
using api.Managers.Notifications;

namespace api.Tools.ReminderCreating;

/// <summary>Fælles for værktøjerne til påmindelser (ren hjælper): tidspunkter i dansk tid, gentagelser og tekster til bekræftelseskortet.</summary>
public static class ReminderToolTexts
{
    /// <summary>Tidspunkter til og fra modellen i dansk tid.</summary>
    public const string LocalFormat = "yyyy-MM-ddTHH:mm";

    private static readonly string[] AcceptedFormats = [LocalFormat, "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH.mm"];
    private static readonly CultureInfo DanishCulture = CultureInfo.GetCultureInfo("da-DK");

    // »15:00«, »15.30«, »kl. 15«, »klokken 9.15« og »9«: kun klokkeslættet (step 93).
    private static readonly Regex ClockOnly = new(@"^(?:(?:kl\.?|klokken)\s*)?(?<h>\d{1,2})(?:[:.](?<m>\d{2}))?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    // »mandag 08:00«, »mandag kl. 8« og »monday 8.30«: en ugedag og klokkeslættet, næste gang det er det (step 94). Det er »hver mandag kl. 8« med
    // recurrence weekly: den lille model skrev kun recurrence og ingen dato, fordi den ikke selv regnede første mandag ud.
    private static readonly Regex WeekdayClock = new(
        @"^(?<d>mandag|tirsdag|onsdag|torsdag|fredag|lørdag|søndag|monday|tuesday|wednesday|thursday|friday|saturday|sunday)\s+(?:(?:kl\.?|klokken|at)\s*)?(?<h>\d{1,2})(?:[:.](?<m>\d{2}))?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static DayOfWeek? WeekdayFrom(string name) => name.ToLowerInvariant() switch
    {
        "mandag" or "monday" => DayOfWeek.Monday,
        "tirsdag" or "tuesday" => DayOfWeek.Tuesday,
        "onsdag" or "wednesday" => DayOfWeek.Wednesday,
        "torsdag" or "thursday" => DayOfWeek.Thursday,
        "fredag" or "friday" => DayOfWeek.Friday,
        "lørdag" or "saturday" => DayOfWeek.Saturday,
        "søndag" or "sunday" => DayOfWeek.Sunday,
        _ => null
    };

    public static bool TryParseLocal(string? value, out DateTime local) =>
        DateTime.TryParseExact(value?.Trim(), AcceptedFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out local);

    /// <summary>
    /// Tidspunktet dueAt som UTC (step 93). dueAt kan være dansk tid som YYYY-MM-DDTHH:mm, kun klokkeslættet (15:00: næste gang uret viser det, i dag,
    /// hvis det ikke er passeret, ellers i morgen), eller et bestemt øjeblik: UTC med Z, en forskydning som +01:00 eller et Unix-tidsstempel (step 92,
    /// <see cref="TimeInput"/>). Giver false med en forklaring til modellen, når det ikke kan læses, eller klokkeslættet ikke findes.
    /// </summary>
    public static bool TryResolveDue(string? value, DateTime nowUtc, TimeZoneInfo zone, out DateTime dueUtc, out string? error)
    {
        dueUtc = default;
        error = null;
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            error = DueFormats;
            return false;
        }

        if (ClockOnly.Match(text) is { Success: true } clock)
        {
            var hour = int.Parse(clock.Groups["h"].Value, CultureInfo.InvariantCulture);
            var minute = clock.Groups["m"].Success ? int.Parse(clock.Groups["m"].Value, CultureInfo.InvariantCulture) : 0;
            if (hour > 23 || minute > 59)
            {
                error = $"Klokkeslættet »{text}« findes ikke. {DueFormats}";
                return false;
            }

            var localNow = ReminderSchedule.ToLocal(nowUtc, zone);
            var next = localNow.Date.AddHours(hour).AddMinutes(minute);
            dueUtc = ReminderSchedule.ToUtc(next <= localNow ? next.AddDays(1) : next, zone);
            return true;
        }

        if (WeekdayClock.Match(text) is { Success: true } weekdayClock && WeekdayFrom(weekdayClock.Groups["d"].Value) is { } weekday)
        {
            var hour = int.Parse(weekdayClock.Groups["h"].Value, CultureInfo.InvariantCulture);
            var minute = weekdayClock.Groups["m"].Success ? int.Parse(weekdayClock.Groups["m"].Value, CultureInfo.InvariantCulture) : 0;
            if (hour > 23 || minute > 59)
            {
                error = $"Klokkeslættet »{text}« findes ikke. {DueFormats}";
                return false;
            }

            var localNow = ReminderSchedule.ToLocal(nowUtc, zone);
            var next = localNow.Date.AddDays(((int)weekday - (int)localNow.DayOfWeek + 7) % 7).AddHours(hour).AddMinutes(minute);
            dueUtc = ReminderSchedule.ToUtc(next <= localNow ? next.AddDays(7) : next, zone);
            return true;
        }

        if (TryParseLocal(text, out var local))
        {
            dueUtc = ReminderSchedule.ToUtc(local, zone);
            return true;
        }

        if (TimeInput.TryParse(text, out var input))
        {
            var instant = input.Resolve(zone, out var exists, out _);
            if (!exists)
            {
                error = $"Klokkeslættet {text} findes ikke i Danmark, fordi uret stilles frem. Vælg et andet klokkeslæt.";
                return false;
            }

            dueUtc = instant.UtcDateTime;
            return true;
        }

        error = DueFormats;
        return false;
    }

    private const string DueFormats =
        "dueAt skal være et klokkeslæt som 15:00 (næste gang uret viser det), en ugedag og et klokkeslæt som mandag 08:00 (næste gang), dansk tid som " +
        "YYYY-MM-DDTHH:mm, fx 2026-12-04T09:00, eller UTC med Z, fx 2026-12-04T08:00Z.";

    /// <summary>Til modellen: "2026-11-27T14:30" i dansk tid.</summary>
    public static string Local(DateTime utc, TimeZoneInfo zone) =>
        ReminderSchedule.ToLocal(utc, zone).ToString(LocalFormat, CultureInfo.InvariantCulture);

    /// <summary>Til modellen: ugedagen på dansk.</summary>
    public static string Weekday(DateTime utc, TimeZoneInfo zone) =>
        DanishCulture.DateTimeFormat.GetDayName(ReminderSchedule.ToLocal(utc, zone).DayOfWeek);

    /// <summary>Til brugeren: "fredag 27. november kl. 14.30".</summary>
    public static string DanishText(DateTime local) => local.ToString("dddd d. MMMM 'kl.' HH.mm", DanishCulture);

    /// <summary>Til modellen (step 93): påmindelsen er oprettet og kommer som notifikation og push, så den ikke gemmer den i hukommelsen eller spørger igen.</summary>
    public static string CreatedMessage(string text, DateTime local, ReminderRecurrence recurrence) =>
        $"Påmindelsen »{text}« er oprettet og kommer som notifikation og push {DanishText(local)}{RecurrenceText(Name(recurrence))}. " +
        "Sig det kort til brugeren. Den skal ikke også gemmes i hukommelsen.";

    public static string Name(ReminderRecurrence recurrence) => recurrence switch
    {
        ReminderRecurrence.Daily => "daily",
        ReminderRecurrence.Weekly => "weekly",
        ReminderRecurrence.Monthly => "monthly",
        _ => "none"
    };

    public static ReminderRecurrence ParseRecurrence(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        null or "" or "none" => ReminderRecurrence.None,
        "daily" => ReminderRecurrence.Daily,
        "weekly" => ReminderRecurrence.Weekly,
        "monthly" => ReminderRecurrence.Monthly,
        _ => throw new ToolException("recurrence skal være none, daily, weekly eller monthly.")
    };

    /// <summary>Til bekræftelseskortet: ", hver dag".</summary>
    public static string RecurrenceText(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "daily" => ", hver dag",
        "weekly" => ", hver uge",
        "monthly" => ", hver måned",
        _ => string.Empty
    };
}
