using System.Globalization;
using System.Text.Json;
using api.Data.Models;
using api.Extensions;
using api.Repositories.CalendarEvents;
using api.Repositories.CalendarEvents.Dtos;
using api.Tools.CalendarReading.Dtos;
using api.Tools.ReminderCreating;

namespace api.Tools.CalendarReading;

/// <summary>
/// Fælles for kalenderens værktøjer (ren hjælper, step 21): datoer og tidspunkter i dansk tid til og fra modellen, gentagelser, tekster til
/// bekræftelseskortet og aftalerne som små resultater. Tidspunkterne gemmes i UTC, men modellen ser og giver dem altid i dansk tid.
/// </summary>
public static class CalendarToolTexts
{
    /// <summary>Datoer til og fra modellen.</summary>
    public const string DateFormat = "yyyy-MM-dd";

    /// <summary>Klokkeslæt til modellen.</summary>
    public const string TimeFormat = "HH:mm";

    /// <summary>Længden af en ny aftale, når modellen ikke giver slutningen.</summary>
    public const int DefaultDurationMinutes = 60;

    /// <summary>Så mange aftaler får modellen højst på én gang.</summary>
    public const int MaxEvents = 100;

    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    public static bool TryParseDate(string? value, out DateOnly date) =>
        DateOnly.TryParseExact(value?.Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    /// <summary>En dato fra modellen, eller standarden, når den ikke er givet.</summary>
    public static DateOnly DateOrDefault(string? value, string name, DateOnly fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }

        return TryParseDate(value, out var date) && date.Year is >= CalendarEventLimits.MinYear and <= CalendarEventLimits.MaxYear
            ? date
            : throw new ToolException($"{name} skal være en dato som YYYY-MM-DD mellem år 1900 og 2200, fx 2026-12-03.");
    }

    public static bool TryParseTime(string? value, out TimeOnly time) =>
        TimeOnly.TryParseExact(value?.Trim(), [TimeFormat, "H:mm", "HH.mm", "H.mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out time);

    /// <summary>I dag i dansk tid.</summary>
    public static DateOnly Today(TimeProvider time) =>
        DateOnly.FromDateTime(TimeZoneHelper.ToLocal(time.GetUtcNow().UtcDateTime, time.LocalTimeZone));

    public static string Weekday(DateOnly date) => Danish.DateTimeFormat.GetDayName(date.DayOfWeek);

    public static string Name(CalendarRecurrence recurrence) => recurrence switch
    {
        CalendarRecurrence.Daily => "daily",
        CalendarRecurrence.Weekly => "weekly",
        CalendarRecurrence.Monthly => "monthly",
        CalendarRecurrence.Yearly => "yearly",
        _ => "none"
    };

    public static CalendarRecurrence ParseRecurrence(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        null or "" or "none" => CalendarRecurrence.None,
        "daily" => CalendarRecurrence.Daily,
        "weekly" => CalendarRecurrence.Weekly,
        "monthly" => CalendarRecurrence.Monthly,
        "yearly" => CalendarRecurrence.Yearly,
        _ => throw new ToolException("recurrence skal være none, daily, weekly, monthly eller yearly.")
    };

    /// <summary>Til bekræftelseskortet: "hver uge til 18. december".</summary>
    public static string RecurrenceText(CalendarRecurrence recurrence, DateOnly? until)
    {
        var text = recurrence switch
        {
            CalendarRecurrence.Daily => "hver dag",
            CalendarRecurrence.Weekly => "hver uge",
            CalendarRecurrence.Monthly => "hver måned",
            CalendarRecurrence.Yearly => "hvert år",
            _ => string.Empty
        };
        return text.Length > 0 && until is { } last ? $"{text} til {last.ToString("d. MMMM yyyy", Danish)}" : text;
    }

    /// <summary>Til bekræftelseskortet: "påmindelse 15 minutter før".</summary>
    public static string ReminderText(int? minutes) => minutes switch
    {
        null => "uden påmindelse",
        0 => "påmindelse, når den begynder",
        1 => "påmindelse 1 minut før",
        60 => "påmindelse 1 time før",
        1440 => "påmindelse 1 dag før",
        { } m when m % 1440 == 0 => $"påmindelse {m / 1440} dage før",
        { } m when m % 60 == 0 => $"påmindelse {m / 60} timer før",
        { } m => $"påmindelse {m} minutter før"
    };

    /// <summary>
    /// Til brugeren: "torsdag 3. december kl. 10.00-11.00", "torsdag 3. december kl. 22.00 til fredag 4. december kl. 1.00",
    /// "fredag 4. december (hele dagen)" eller "fredag 4. december til søndag 6. december (hele dagen)". Tiderne er dansk tid.
    /// </summary>
    public static string When(bool isAllDay, DateTime localStart, DateTime localEnd, DateOnly startDate, DateOnly lastDate)
    {
        if (isAllDay)
        {
            return startDate == lastDate
                ? $"{startDate.ToString("dddd d. MMMM", Danish)} (hele dagen)"
                : $"{startDate.ToString("dddd d. MMMM", Danish)} til {lastDate.ToString("dddd d. MMMM", Danish)} (hele dagen)";
        }

        var start = localStart.ToString("dddd d. MMMM 'kl.' HH.mm", Danish);
        return localStart.Date == localEnd.Date || localEnd == localStart.Date.AddDays(1)
            ? $"{start}-{localEnd.ToString("HH.mm", Danish)}"
            : $"{start} til {localEnd.ToString("dddd d. MMMM 'kl.' HH.mm", Danish)}";
    }

    /// <summary>Hvornår en gemt aftale (første gang) er, til bekræftelseskortet.</summary>
    public static string When(CalendarEventFieldsDto calendarEvent, TimeZoneInfo zone) => calendarEvent.IsAllDay
        ? When(true, default, default, calendarEvent.StartDate!.Value, calendarEvent.EndDate!.Value)
        : When(false, TimeZoneHelper.ToLocal(calendarEvent.StartsAt!.Value, zone), TimeZoneHelper.ToLocal(calendarEvent.EndsAt!.Value, zone), default, default);

    /// <summary>
    /// Tidspunkterne fra modellen: start som dansk tid (YYYY-MM-DDTHH:mm) eller en dato (YYYY-MM-DD) for en heldagsaftale, og slutningen
    /// som dansk tid eller den sidste dato, ellers længden i minutter eller defaultMinutes (aftaler med klokkeslæt) og defaultDays (heldag).
    /// </summary>
    public static void ApplyTimes(CalendarEventFieldsDto dto, string? start, string? end, int? durationMinutes, int defaultMinutes, int defaultDays,
        TimeZoneInfo zone)
    {
        if (ReminderToolTexts.TryParseLocal(start, out var localStart))
        {
            DateTime localEnd;
            if (!string.IsNullOrWhiteSpace(end))
            {
                localEnd = ReminderToolTexts.TryParseLocal(end, out var parsed)
                    ? parsed
                    : throw new ToolException("end skal være dansk tid som YYYY-MM-DDTHH:mm, når start har et klokkeslæt.");
            }
            else
            {
                var minutes = durationMinutes ?? defaultMinutes;
                localEnd = minutes is >= 1 and <= 14 * 24 * 60
                    ? localStart.AddMinutes(minutes)
                    : throw new ToolException("durationMinutes skal være mellem 1 og 20160 (14 dage).");
            }

            dto.IsAllDay = false;
            dto.StartsAt = TimeZoneHelper.ToUtc(localStart, zone);
            dto.EndsAt = TimeZoneHelper.ToUtc(localEnd, zone);
            dto.StartDate = null;
            dto.EndDate = null;
            return;
        }

        if (TryParseDate(start, out var firstDay))
        {
            DateOnly lastDay;
            if (!string.IsNullOrWhiteSpace(end))
            {
                lastDay = TryParseDate(end, out var parsed)
                    ? parsed
                    : throw new ToolException("end skal være den sidste dato som YYYY-MM-DD, når start er en dato (heldagsaftale).");
            }
            else
            {
                lastDay = firstDay.AddDays(Math.Max(1, defaultDays) - 1);
            }

            dto.IsAllDay = true;
            dto.StartDate = firstDay;
            dto.EndDate = lastDay;
            dto.StartsAt = null;
            dto.EndsAt = null;
            dto.ReminderMinutes = null;
            return;
        }

        throw new ToolException("start skal være dansk tid som YYYY-MM-DDTHH:mm, fx 2026-12-03T10:00, eller en dato som YYYY-MM-DD til en heldagsaftale.");
    }

    /// <summary>Påmindelsen fra modellen: -1 er ingen, ellers minutter før.</summary>
    public static int? Reminder(int value) => value < 0 ? null : value;

    /// <summary>Reglerne for aftaler (CalendarEventRules) som en fejl, modellen kan rette.</summary>
    public static void Validate(CalendarEventFieldsDto dto, TimeZoneInfo zone)
    {
        var errors = CalendarEventRules.Validate(dto, zone);
        if (errors.Count > 0)
        {
            throw new ToolException(string.Join(" ", errors.Select(x => x.Message)));
        }
    }

    /// <summary>
    /// En aftale, der ikke gentages, må ikke være slut, før den oprettes eller flyttes. Ellers er datoen sikkert regnet forkert (livetesten:
    /// modellen ville booke "torsdag" dagen før). Fejlen siger, hvad klokken er, og foreslår samme ugedag næste gang, når datoen er i den
    /// forløbne uge.
    /// </summary>
    public static void EnsureNotPast(CalendarEventFieldsDto dto, TimeProvider time)
    {
        if (dto.Recurrence != CalendarRecurrence.None)
        {
            return;
        }

        var zone = time.LocalTimeZone;
        var nowUtc = time.GetUtcNow().UtcDateTime;
        var today = Today(time);
        var past = dto.IsAllDay ? dto.EndDate < today : dto.EndsAt <= nowUtc;
        if (!past)
        {
            return;
        }

        var first = dto.IsAllDay ? dto.StartDate!.Value : DateOnly.FromDateTime(TimeZoneHelper.ToLocal(dto.StartsAt!.Value, zone));
        var hint = string.Empty;
        if (first > today.AddDays(-7))
        {
            var next = first;
            while (next <= today)
            {
                next = next.AddDays(7);
            }

            hint = $" Mente du {Weekday(next)} {next.ToString(DateFormat, CultureInfo.InvariantCulture)}?";
        }

        var nowText = TimeZoneHelper.ToLocal(nowUtc, zone).ToString("dddd yyyy-MM-dd 'kl.' HH:mm", Danish);
        throw new ToolException($"Aftalen ligger før nu. Det er {nowText}.{hint} Spørg brugeren, hvis du er i tvivl om datoen.");
    }

    public static CalendarEventItemDto ToItem(CalendarOccurrenceDto occurrence, TimeZoneInfo zone)
    {
        var start = TimeZoneHelper.ToLocal(occurrence.StartsAt, zone);
        var end = TimeZoneHelper.ToLocal(occurrence.EndsAt, zone);
        return new CalendarEventItemDto
        {
            EventId = occurrence.EventId,
            Title = occurrence.Title,
            Date = occurrence.Date.ToString(DateFormat, CultureInfo.InvariantCulture),
            Weekday = Weekday(occurrence.Date),
            AllDay = occurrence.IsAllDay,
            Start = occurrence.IsAllDay ? null : start.ToString(TimeFormat, CultureInfo.InvariantCulture),
            End = occurrence.IsAllDay ? null : end.ToString(TimeFormat, CultureInfo.InvariantCulture),
            LastDate = occurrence.LastDate == occurrence.Date ? null : occurrence.LastDate.ToString(DateFormat, CultureInfo.InvariantCulture),
            Location = occurrence.Location,
            Description = occurrence.Description?.ToExcerpt(300),
            Recurrence = Name(occurrence.Recurrence),
            ReminderMinutes = occurrence.ReminderMinutes
        };
    }

    public static CalendarEventResultDto ToResult(CalendarEventDto calendarEvent, TimeZoneInfo zone)
    {
        var first = CalendarSchedule.FirstDate(calendarEvent, zone);
        return new CalendarEventResultDto
        {
            EventId = calendarEvent.Id,
            Title = calendarEvent.Title,
            AllDay = calendarEvent.IsAllDay,
            Start = calendarEvent.IsAllDay
                ? calendarEvent.StartDate!.Value.ToString(DateFormat, CultureInfo.InvariantCulture)
                : ReminderToolTexts.Local(calendarEvent.StartsAt!.Value, zone),
            End = calendarEvent.IsAllDay
                ? calendarEvent.EndDate!.Value.ToString(DateFormat, CultureInfo.InvariantCulture)
                : ReminderToolTexts.Local(calendarEvent.EndsAt!.Value, zone),
            Weekday = Weekday(first),
            Location = calendarEvent.Location,
            Recurrence = Name(calendarEvent.Recurrence),
            RecurrenceUntil = calendarEvent.RecurrenceUntil?.ToString(DateFormat, CultureInfo.InvariantCulture),
            ReminderMinutes = calendarEvent.ReminderMinutes
        };
    }

    public static string? Text(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    public static int? Number(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetInt32(out var number)
            ? number
            : null;

    public static Guid? Id(string? value) => Guid.TryParse(value?.Trim(), out var id) ? id : null;
}
