using System.Globalization;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Calendar;

namespace web.ViewModels.Calendar;

/// <summary>
/// Kalenderens visninger og formularer. Dato og klokkeslæt er serverens lokale tid (dansk tid i Docker) og sendes til api i UTC. Visningerne
/// er dag, uge (mandag til søndag), maaned (hele uger fra mandag) og dagsorden (dagen og de næste 7 dage, kun dage med aftaler).
/// </summary>
public static class CalendarViewModelMapper
{
    public const string DateFormat = "yyyy-MM-dd";
    public const int DefaultReminderMinutes = 15;

    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    public static readonly (string Value, string Name)[] Views = [("dag", "Dag"), ("uge", "Uge"), ("maaned", "Måned"), ("dagsorden", "Dagsorden")];

    public static readonly (string Value, string Name)[] Recurrences =
        [("None", "Gentages ikke"), ("Daily", "Hver dag"), ("Weekly", "Hver uge"), ("Monthly", "Hver måned"), ("Yearly", "Hvert år")];

    public static readonly (string Value, string Name)[] Reminders =
    [
        ("", "Ingen påmindelse"), ("0", "Når den begynder"), ("5", "5 minutter før"), ("10", "10 minutter før"), ("15", "15 minutter før"),
        ("30", "30 minutter før"), ("60", "1 time før"), ("120", "2 timer før"), ("1440", "1 dag før")
    ];

    /// <summary>Så mange aftaler vises pr. dag i månedsvisningen.</summary>
    public const int MonthDayEvents = 3;

    public static string ParseView(string? value) => Views.Any(x => x.Value == value) ? value! : "uge";

    public static DateOnly? ParseDate(string? value) =>
        DateOnly.TryParseExact(value, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) && date.Year is >= 1900 and <= 2200 ? date : null;

    public static string Text(DateOnly date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);

    public static DateOnly Today(DateTime nowUtc) => DateOnly.FromDateTime(DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc).ToLocalTime());

    /// <summary>Starten af en lokal dag (kl. 0.00) i UTC.</summary>
    public static DateTime StartUtc(DateOnly date) => date.ToDateTime(TimeOnly.MinValue).LocalToUtc();

    /// <summary>Dagene, visningen viser, fra og med From til To.</summary>
    public static (DateOnly From, DateOnly To) Period(string view, DateOnly date)
    {
        switch (view)
        {
            case "dag":
                return (date, date.AddDays(1));
            case "maaned":
            {
                var first = new DateOnly(date.Year, date.Month, 1);
                var last = first.AddMonths(1).AddDays(-1);
                return (Monday(first), Monday(last).AddDays(7));
            }
            case "dagsorden":
                return (date, date.AddDays(8));
            default:
                return (Monday(date), Monday(date).AddDays(7));
        }
    }

    public static IndexCalendarViewModel ToIndexCalendarViewModel(this List<CalendarOccurrenceDto> occurrences, string view, DateOnly date, DateOnly today,
        string? message, string? error)
    {
        var (from, to) = Period(view, date);
        var days = new List<CalendarDayViewModel>();
        var titleOrder = StringComparer.Create(Danish, true);
        for (var day = from; day < to; day = day.AddDays(1))
        {
            days.Add(new CalendarDayViewModel
            {
                Date = day,
                Heading = Capitalize(day.ToString("dddd d. MMMM", Danish)),
                ShortDay = day.ToString("ddd", Danish),
                DayOfMonth = day.Day,
                IsToday = day == today,
                RelativeText = day == today ? "I dag" : day == today.AddDays(1) ? "I morgen" : null,
                InMonth = view != "maaned" || day.Month == date.Month,
                Events = occurrences.Where(x => x.Date <= day && x.LastDate >= day)
                    .OrderBy(x => !x.IsAllDay).ThenBy(x => x.StartsAt).ThenBy(x => x.Title, titleOrder)
                    .Select(x => x.ToCalendarEventItemViewModel(day))
                    .ToList()
            });
        }

        var (previous, next) = view switch
        {
            "dag" => (date.AddDays(-1), date.AddDays(1)),
            "maaned" => (date.AddMonths(-1), date.AddMonths(1)),
            "dagsorden" => (date.AddDays(-8), date.AddDays(8)),
            _ => (date.AddDays(-7), date.AddDays(7))
        };
        return new IndexCalendarViewModel
        {
            View = view,
            DateText = Text(date),
            TodayText = Text(today),
            PreviousText = Text(previous),
            NextText = Text(next),
            PeriodTitle = PeriodTitle(view, date, today),
            Views = Views.Select(x => new OptionViewModel { Value = x.Value, Name = x.Name }).ToList(),
            Days = view == "dagsorden" ? days.Where(x => x.Events.Count > 0).ToList() : days,
            WeekdayNames = Enumerable.Range(0, 7).Select(i => Danish.DateTimeFormat.GetAbbreviatedDayName((DayOfWeek)((i + 1) % 7))).ToList(),
            MonthDayEvents = MonthDayEvents,
            Message = message,
            Error = error
        };
    }

    public static string PeriodTitle(string view, DateOnly date, DateOnly today)
    {
        switch (view)
        {
            case "dag":
                return Capitalize(date.ToString("dddd d. MMMM yyyy", Danish));
            case "maaned":
                return Capitalize(date.ToString("MMMM yyyy", Danish));
            case "dagsorden":
                return date == today ? "I dag og de næste 7 dage" : Range(date, date.AddDays(7));
            default:
            {
                var monday = Monday(date);
                return $"Uge {ISOWeek.GetWeekOfYear(monday.ToDateTime(TimeOnly.MinValue))} · {Range(monday, monday.AddDays(6))}";
            }
        }
    }

    public static NewCalendarViewModel ToNewCalendarViewModel(DateOnly? date, string? view, DateTime nowUtc)
    {
        // Standard: næste hele time i dag, ellers kl. 9 på den valgte dag.
        var local = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc).ToLocalTime();
        var day = date ?? DateOnly.FromDateTime(local);
        var start = day == DateOnly.FromDateTime(local) && local.Hour < 22 ? new TimeOnly(local.Hour + 1, 0) : new TimeOnly(9, 0);
        return new NewCalendarViewModel
        {
            StartDate = day,
            StartTime = start.ToString("HH:mm", CultureInfo.InvariantCulture),
            EndTime = start.AddHours(1).ToString("HH:mm", CultureInfo.InvariantCulture),
            ReminderMinutes = DefaultReminderMinutes.ToString(CultureInfo.InvariantCulture),
            Visning = view is null ? null : ParseView(view)
        }.WithOptions();
    }

    public static EditCalendarViewModel ToEditCalendarViewModel(this CalendarEventDto calendarEvent, DateOnly? occurrenceDate, string? view)
    {
        var model = new EditCalendarViewModel
        {
            Id = calendarEvent.Id,
            Title = calendarEvent.Title,
            IsAllDay = calendarEvent.IsAllDay,
            Location = calendarEvent.Location,
            Description = calendarEvent.Description,
            Recurrence = Recurrences.Any(x => x.Value == calendarEvent.Recurrence) ? calendarEvent.Recurrence : "None",
            RecurrenceUntil = calendarEvent.RecurrenceUntil,
            ReminderMinutes = calendarEvent.ReminderMinutes?.ToString(CultureInfo.InvariantCulture),
            OccurrenceDate = occurrenceDate,
            Visning = view is null ? null : ParseView(view)
        }.WithSaved(calendarEvent);
        if (calendarEvent.IsAllDay)
        {
            model.StartDate = calendarEvent.StartDate;
            model.EndDate = calendarEvent.EndDate == calendarEvent.StartDate ? null : calendarEvent.EndDate;
        }
        else
        {
            var start = DateTime.SpecifyKind(calendarEvent.StartsAt!.Value, DateTimeKind.Utc).ToLocalTime();
            var end = DateTime.SpecifyKind(calendarEvent.EndsAt!.Value, DateTimeKind.Utc).ToLocalTime();
            model.StartDate = DateOnly.FromDateTime(start);
            model.StartTime = start.ToString("HH:mm", CultureInfo.InvariantCulture);
            model.EndTime = end.ToString("HH:mm", CultureInfo.InvariantCulture);
            model.EndDate = end.Date == start.Date ? null : DateOnly.FromDateTime(end);
        }

        return model.WithOptions();
    }

    /// <summary>
    /// Felterne på Ret aftale, der kun vises (controllers.md regel 33): titlen, som den er gemt (til Start møde og Slet), om aftalen gentages,
    /// de aflyste gange og dagen, der kan aflyses. Bruges også, når formularen vises igen med en fejl.
    /// </summary>
    public static EditCalendarViewModel WithSaved(this EditCalendarViewModel model, CalendarEventDto saved)
    {
        model.SavedTitle = saved.Title;
        model.IsRecurring = saved.Recurrence != "None";
        model.FromAssistant = saved.Source == "Assistant";
        model.OccurrenceDate = model.IsRecurring ? model.OccurrenceDate : null;
        model.OccurrenceText = model.OccurrenceDate?.ToString("dddd d. MMMM", Danish);
        model.CancelledText = saved.CancelledDates.Count == 0
            ? null
            : "Aflyst " + Join(saved.CancelledDates.Order().Select(x => x.ToString("d. MMMM yyyy", Danish)).ToList());
        return model;
    }

    /// <summary>Valgene til Gentag og Påmindelse. Bruges også, når formularen vises igen med en fejl.</summary>
    public static T WithOptions<T>(this T model) where T : CalendarFormViewModel
    {
        model.RecurrenceOptions = Recurrences.Select(x => new OptionViewModel { Value = x.Value, Name = x.Name }).ToList();
        model.ReminderOptions = Reminders.Select(x => new OptionViewModel { Value = x.Value, Name = x.Name }).ToList();
        return model;
    }

    /// <summary>
    /// Formularens felter som en aftale til api, eller fejlene med feltets navn: klokkeslæt til en aftale med klokkeslæt, og slutningen efter
    /// starten. En heldagsaftale har ingen påmindelse. De øvrige regler tjekker api (fejlene vises ved felterne med ToFormErrors).
    /// </summary>
    public static (SaveCalendarEventRequestDto? Request, List<(string Field, string Message)> Errors) ToSaveCalendarEventRequestDto(this CalendarFormViewModel model)
    {
        var errors = new List<(string Field, string Message)>();
        var request = new SaveCalendarEventRequestDto
        {
            Title = model.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            Location = string.IsNullOrWhiteSpace(model.Location) ? null : model.Location.Trim(),
            IsAllDay = model.IsAllDay,
            Recurrence = Recurrences.Any(x => x.Value == model.Recurrence) ? model.Recurrence : "None"
        };
        request.RecurrenceUntil = request.Recurrence == "None" ? null : model.RecurrenceUntil;
        var startDate = model.StartDate!.Value;
        var endDate = model.EndDate ?? startDate;
        if (model.IsAllDay)
        {
            if (endDate < startDate)
            {
                errors.Add((nameof(model.EndDate), "Slutdatoen må ikke være før datoen."));
            }

            request.StartDate = startDate;
            request.EndDate = endDate;
            return (errors.Count == 0 ? request : null, errors);
        }

        var start = Time(model.StartTime);
        var end = Time(model.EndTime);
        if (start is null)
        {
            errors.Add((nameof(model.StartTime), "Vælg, hvornår aftalen begynder."));
        }

        if (end is null)
        {
            errors.Add((nameof(model.EndTime), "Vælg, hvornår aftalen slutter."));
        }

        if (start is null || end is null)
        {
            return (null, errors);
        }

        request.StartsAt = startDate.ToDateTime(start.Value).LocalToUtc();
        request.EndsAt = endDate.ToDateTime(end.Value).LocalToUtc();
        if (request.EndsAt <= request.StartsAt)
        {
            errors.Add((nameof(model.EndTime), model.EndDate is null
                ? "Aftalen skal slutte, efter den begynder. Vælg en slutdato, hvis den slutter en anden dag."
                : "Aftalen skal slutte, efter den begynder."));
        }

        request.ReminderMinutes = int.TryParse(model.ReminderMinutes, NumberStyles.None, CultureInfo.InvariantCulture, out var minutes) ? minutes : null;
        return (errors.Count == 0 ? request : null, errors);
    }

    /// <summary>api's feltnavne som formularens: StartsAt er Fra og EndsAt er Til.</summary>
    public static Dictionary<string, string[]> ToFormErrors(IReadOnlyDictionary<string, string[]> errors) =>
        errors.GroupBy(x => x.Key.ToLowerInvariant() switch
            {
                "startsat" => nameof(CalendarFormViewModel.StartTime),
                "endsat" => nameof(CalendarFormViewModel.EndTime),
                _ => x.Key
            })
            .ToDictionary(x => x.Key, x => x.SelectMany(y => y.Value).ToArray());

    public static readonly string[] FormFields =
    [
        nameof(CalendarFormViewModel.Title), nameof(CalendarFormViewModel.StartDate), nameof(CalendarFormViewModel.StartTime),
        nameof(CalendarFormViewModel.EndTime), nameof(CalendarFormViewModel.EndDate), nameof(CalendarFormViewModel.Location),
        nameof(CalendarFormViewModel.Description), nameof(CalendarFormViewModel.Recurrence), nameof(CalendarFormViewModel.RecurrenceUntil),
        nameof(CalendarFormViewModel.ReminderMinutes)
    ];

    /// <summary>
    /// Beskeden efter Gem: "Aftalen »Tandlæge« er gemt torsdag 3. december kl. 10.00." og for en aftale, der gentages,
    /// "Aftalen »Ugemøde« er gemt og gentages hver uge fra mandag 30. november kl. 09.00."
    /// </summary>
    public static string SavedText(CalendarEventDto calendarEvent, string verb)
    {
        var when = calendarEvent.IsAllDay
            ? calendarEvent.StartDate!.Value.ToString("dddd d. MMMM", Danish)
            : DateTime.SpecifyKind(calendarEvent.StartsAt!.Value, DateTimeKind.Utc).ToLocalTime().ToString("dddd d. MMMM 'kl.' HH.mm", Danish);
        var recurrence = Recurrences.FirstOrDefault(x => x.Value == calendarEvent.Recurrence && x.Value != "None").Name;
        return recurrence is null
            ? $"Aftalen »{calendarEvent.Title}« er {verb} {when}."
            : $"Aftalen »{calendarEvent.Title}« er {verb} og gentages {recurrence.ToLower(Danish)} fra {when}.";
    }

    /// <summary>Dagen, aftalen begynder første gang (lokal tid), til at vise den i kalenderen efter Gem.</summary>
    public static DateOnly FirstDate(CalendarEventDto calendarEvent) => calendarEvent.IsAllDay
        ? calendarEvent.StartDate!.Value
        : DateOnly.FromDateTime(DateTime.SpecifyKind(calendarEvent.StartsAt!.Value, DateTimeKind.Utc).ToLocalTime());

    public static string DayText(DateOnly date) => date.ToString("dddd d. MMMM", Danish);

    private static CalendarEventItemViewModel ToCalendarEventItemViewModel(this CalendarOccurrenceDto occurrence, DateOnly day)
    {
        var start = DateTime.SpecifyKind(occurrence.StartsAt, DateTimeKind.Utc).ToLocalTime().ToString("HH.mm", Danish);
        var end = DateTime.SpecifyKind(occurrence.EndsAt, DateTimeKind.Utc).ToLocalTime().ToString("HH.mm", Danish);
        var time = occurrence.IsAllDay ? "Hele dagen"
            : occurrence.Date == occurrence.LastDate ? $"{start}-{end}"
            : day == occurrence.Date ? $"Fra {start}"
            : day == occurrence.LastDate ? $"Til {end}"
            : "Hele dagen";
        return new CalendarEventItemViewModel
        {
            EventId = occurrence.EventId,
            Title = occurrence.Title,
            TimeText = time,
            StartText = occurrence.IsAllDay || day != occurrence.Date ? null : start,
            Location = occurrence.Location,
            IsAllDay = occurrence.IsAllDay,
            Date = occurrence.Date,
            RecurrenceText = occurrence.Recurrence == "None" ? null : Recurrences.FirstOrDefault(x => x.Value == occurrence.Recurrence).Name,
            FromAssistant = occurrence.Source == "Assistant",
            HasReminder = occurrence.ReminderMinutes is not null
        };
    }

    private static TimeOnly? Time(string? value) =>
        TimeOnly.TryParseExact(value?.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time) ? time : null;

    private static DateOnly Monday(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    private static string Range(DateOnly first, DateOnly last) =>
        first.Year != last.Year ? $"{first.ToString("d. MMMM yyyy", Danish)}-{last.ToString("d. MMMM yyyy", Danish)}"
        : first.Month != last.Month ? $"{first.ToString("d. MMMM", Danish)}-{last.ToString("d. MMMM yyyy", Danish)}"
        : $"{first.Day}.-{last.ToString("d. MMMM yyyy", Danish)}";

    private static string Join(List<string> items) => items.Count == 1 ? items[0] : string.Join(", ", items.Take(items.Count - 1)) + " og " + items[^1];

    private static string Capitalize(string text) => text.Length == 0 ? text : char.ToUpper(text[0], Danish) + text[1..];
}
