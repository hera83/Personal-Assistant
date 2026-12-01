using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using api.Tools.DateAndTime.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.DateAndTime;

/// <summary>
/// Tid og dato: klokken nu i dansk tid, ugedage, ISO-ugenumre, datoregning, danske helligdage og omregning mellem tidszoner.
/// Sprogmodeller kender ikke klokken og regner forkert med datoer. Dansk tid er serverens tidszone (TimeProvider.LocalTimeZone),
/// som er Europe/Copenhagen i Docker (docker.md regel 11).
/// </summary>
public class DateAndTimeTool(TimeProvider timeProvider) : ITool
{
    /// <summary>Navnet, brugeren ser. Systembeskeden bruger det i reglen for værktøjet (ConversationPromptBuilder).</summary>
    public const string Title = "Tid og dato";

    private const string DateFormat = "yyyy-MM-dd";
    private static readonly string[] AcceptedDateFormats = [DateFormat, "d-M-yyyy", "d.M.yyyy", "d/M/yyyy", "d. MMMM yyyy", "d. MMM yyyy"];
    private static readonly string[] AcceptedDateTimeFormats = ["yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH.mm"];
    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");
    private IReadOnlyList<AIFunction>? _functions;

    public string Name => "date_time";
    public string DisplayName => Title;
    public string Description => "Klokken nu i dansk tid, ugedage, ugenumre, regning med datoer, danske helligdage og omregning mellem tidszoner.";
    public ToolEffect Effect => ToolEffect.Read;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(GetCurrentDateTime, "get_current_date_time",
            "Returns the current date and time in Danish time (Europe/Copenhagen) with weekday and ISO 8601 week number."),
        AIFunctionFactory.Create(GetDateInfo, "get_date_info",
            "Returns the weekday, ISO 8601 week number, day of year and Danish holiday (if any) for a date."),
        AIFunctionFactory.Create(DaysBetweenDates, "days_between_dates",
            "Counts the days, weeks and Danish working days (Monday to Friday without public holidays) from a start date to an end date. The end date is not included."),
        AIFunctionFactory.Create(AddToDate, "add_to_date",
            "Adds years, months, weeks and days to a date. Use negative numbers to subtract."),
        AIFunctionFactory.Create(ListDanishHolidays, "list_danish_holidays",
            "Lists the Danish public holidays and customary days off in a year with dates and weekdays."),
        AIFunctionFactory.Create(ConvertTimeZone, "convert_time_zone",
            "Converts a date and time from one time zone to another. Use IANA time zone names such as Europe/Copenhagen, UTC or America/New_York.")
    ];

    public string? DescribeCall(string function, JsonElement arguments) => null;

    private CurrentDateTimeDto GetCurrentDateTime()
    {
        var zone = timeProvider.LocalTimeZone;
        var now = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), zone);
        var date = DateOnly.FromDateTime(now.DateTime);
        return new CurrentDateTimeDto
        {
            DateTime = now.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture),
            Date = date.ToString(DateFormat, CultureInfo.InvariantCulture),
            Time = now.ToString("HH:mm", CultureInfo.InvariantCulture),
            Weekday = DanishHolidays.Weekday(date),
            IsoWeek = ISOWeek.GetWeekOfYear(now.DateTime),
            IsoYear = ISOWeek.GetYear(now.DateTime),
            TimeZone = IanaName(zone),
            UtcOffset = now.ToString("zzz", CultureInfo.InvariantCulture),
            IsDaylightSavingTime = zone.IsDaylightSavingTime(now)
        };
    }

    private static DateInfoDto GetDateInfo([Description("The date as YYYY-MM-DD.")] string date)
    {
        var day = ParseDate(date);
        var dateTime = day.ToDateTime(TimeOnly.MinValue);
        var holiday = DanishHolidays.Find(day);
        return new DateInfoDto
        {
            Date = day.ToString(DateFormat, CultureInfo.InvariantCulture),
            Weekday = DanishHolidays.Weekday(day),
            IsoWeek = ISOWeek.GetWeekOfYear(dateTime),
            IsoYear = ISOWeek.GetYear(dateTime),
            DayOfYear = day.DayOfYear,
            IsWeekend = day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday,
            Holiday = holiday?.Name,
            IsPublicHoliday = holiday?.IsPublicHoliday == true
        };
    }

    private static DaysBetweenDto DaysBetweenDates(
        [Description("The start date as YYYY-MM-DD.")] string startDate,
        [Description("The end date as YYYY-MM-DD.")] string endDate)
    {
        var start = ParseDate(startDate);
        var end = ParseDate(endDate);
        var days = end.DayNumber - start.DayNumber;
        var (from, to) = days >= 0 ? (start, end) : (end, start);
        if (to.Year - from.Year > 200)
        {
            throw new ToolException("Intervallet må højst være 200 år.");
        }

        var holidays = Enumerable.Range(from.Year, to.Year - from.Year + 1)
            .Where(x => x is >= DanishHolidays.MinYear and <= DanishHolidays.MaxYear)
            .SelectMany(DanishHolidays.For)
            .Where(x => x.IsPublicHoliday)
            .Select(x => DateOnly.ParseExact(x.Date, DateFormat, CultureInfo.InvariantCulture))
            .ToHashSet();
        var workingDays = 0;
        for (var day = from; day < to; day = day.AddDays(1))
        {
            if (day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !holidays.Contains(day))
            {
                workingDays++;
            }
        }

        return new DaysBetweenDto
        {
            StartDate = start.ToString(DateFormat, CultureInfo.InvariantCulture),
            EndDate = end.ToString(DateFormat, CultureInfo.InvariantCulture),
            Days = days,
            Weeks = Math.Round(days / 7m, 2),
            WorkingDays = days >= 0 ? workingDays : -workingDays
        };
    }

    private static AddToDateDto AddToDate(
        [Description("The date as YYYY-MM-DD.")] string date,
        [Description("Years to add (negative to subtract).")] int years = 0,
        [Description("Months to add (negative to subtract).")] int months = 0,
        [Description("Weeks to add (negative to subtract).")] int weeks = 0,
        [Description("Days to add (negative to subtract).")] int days = 0)
    {
        var start = ParseDate(date);
        DateOnly result;
        try
        {
            result = start.AddYears(years).AddMonths(months).AddDays(weeks * 7 + days);
        }
        catch (ArgumentOutOfRangeException)
        {
            throw new ToolException("Resultatet ligger uden for de datoer, der kan regnes med.");
        }

        return new AddToDateDto
        {
            Date = start.ToString(DateFormat, CultureInfo.InvariantCulture),
            Result = result.ToString(DateFormat, CultureInfo.InvariantCulture),
            Weekday = DanishHolidays.Weekday(result)
        };
    }

    private static HolidaysDto ListDanishHolidays([Description("The year, e.g. 2027.")] int year) =>
        new() { Year = year, Holidays = DanishHolidays.For(year) };

    private static ConvertedTimeDto ConvertTimeZone(
        [Description("The date and time as YYYY-MM-DDTHH:mm.")] string dateTime,
        [Description("The IANA time zone of the given time, e.g. Europe/Copenhagen.")] string fromTimeZone = "Europe/Copenhagen",
        [Description("The IANA time zone to convert to, e.g. UTC or America/New_York.")] string toTimeZone = "UTC")
    {
        var from = FindZone(fromTimeZone);
        var to = FindZone(toTimeZone);
        if (!DateTime.TryParseExact(dateTime.Trim(), AcceptedDateTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var local))
        {
            throw new ToolException($"Ugyldigt tidspunkt '{dateTime}'. Brug formatet YYYY-MM-DDTHH:mm.");
        }

        if (from.IsInvalidTime(local))
        {
            throw new ToolException($"{local:yyyy-MM-dd HH:mm} findes ikke i {fromTimeZone}, fordi uret stilles frem til sommertid.");
        }

        var source = new DateTimeOffset(local, from.GetUtcOffset(local));
        var target = TimeZoneInfo.ConvertTime(source, to);
        return new ConvertedTimeDto
        {
            From = source.ToString("yyyy-MM-ddTHH:mmzzz", CultureInfo.InvariantCulture),
            To = target.ToString("yyyy-MM-ddTHH:mmzzz", CultureInfo.InvariantCulture),
            FromTimeZone = IanaName(from),
            ToTimeZone = IanaName(to),
            Ambiguous = from.IsAmbiguousTime(local)
        };
    }

    private static DateOnly ParseDate(string value)
    {
        var text = value.Trim();
        if (DateOnly.TryParseExact(text, AcceptedDateFormats, Danish, DateTimeStyles.None, out var date) ||
            DateOnly.TryParseExact(text, AcceptedDateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
        {
            return date;
        }

        throw new ToolException($"Ugyldig dato '{value}'. Brug formatet YYYY-MM-DD.");
    }

    private static TimeZoneInfo FindZone(string id)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id.Trim());
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            throw new ToolException($"Ukendt tidszone '{id}'. Brug et IANA-navn som Europe/Copenhagen, UTC eller America/New_York.");
        }
    }

    private static string IanaName(TimeZoneInfo zone) =>
        zone.HasIanaId ? zone.Id : TimeZoneInfo.TryConvertWindowsIdToIanaId(zone.Id, out var iana) ? iana : zone.Id;
}
