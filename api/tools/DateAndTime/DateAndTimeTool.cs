using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using api.Extensions;
using api.Tools.DateAndTime.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.DateAndTime;

/// <summary>
/// Tid og dato: klokken nu i dansk tid, ugedage, ISO-ugenumre, datoregning, danske helligdage, omregning mellem tidszoner og til og fra UTC (step 92).
/// Sprogmodeller kender ikke klokken og regner forkert med datoer. Dansk tid er serverens tidszone (TimeProvider.LocalTimeZone),
/// som er Europe/Copenhagen i Docker (docker.md regel 11).
/// </summary>
public class DateAndTimeTool(TimeProvider timeProvider) : ITool
{
    /// <summary>Navnet, brugeren ser. Systembeskeden bruger det i reglen for værktøjet (ConversationPromptBuilder).</summary>
    public const string Title = "Tid og dato";

    private const string DateFormat = "yyyy-MM-dd";
    private static readonly string[] AcceptedDateFormats = [DateFormat, "d-M-yyyy", "d.M.yyyy", "d/M/yyyy", "d. MMMM yyyy", "d. MMM yyyy"];
    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");
    private IReadOnlyList<AIFunction>? _functions;

    public string Name => "date_time";
    public string DisplayName => Title;
    public string Description => "Klokken nu i dansk tid, ugedage, ugenumre, regning med datoer, danske helligdage, omregning mellem tidszoner og omregning af tidspunkter til og fra UTC.";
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
            "Converts a date and time from one time zone to another. Use IANA time zone names such as Europe/Copenhagen, UTC or America/New_York. " +
            "A time that ends with Z or an offset such as +01:00, or a Unix timestamp, keeps its own zone."),
        AIFunctionFactory.Create(TimeToUtc, "time_to_utc",
            "Converts a local time (Danish time, Europe/Copenhagen, unless another time zone is given) to UTC and returns it as ISO 8601 with Z and as a Unix timestamp. " +
            "Always use it when a function needs a UTC time, instead of calculating the offset yourself. Summer time is handled."),
        AIFunctionFactory.Create(TimeFromUtc, "time_from_utc",
            "Converts a UTC time (ISO 8601 with Z, or a Unix timestamp in seconds or milliseconds) to local time (Danish time, Europe/Copenhagen, unless another time zone is given) with the weekday. " +
            "Always use it to show the user a time that is given in UTC, instead of calculating the offset yourself.")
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
        [Description("The date and time as YYYY-MM-DDTHH:mm. It can end with Z or an offset such as +01:00, or be a Unix timestamp.")] string dateTime,
        [Description("The IANA time zone of the given time, e.g. Europe/Copenhagen.")] string fromTimeZone = "Europe/Copenhagen",
        [Description("The IANA time zone to convert to, e.g. UTC or America/New_York.")] string toTimeZone = "UTC")
    {
        var from = FindZone(fromTimeZone);
        var to = FindZone(toTimeZone);
        var input = ParseTime(dateTime);
        var source = Resolve(input, from, fromTimeZone, out var ambiguous);
        var target = TimeZoneInfo.ConvertTime(source, to);
        return new ConvertedTimeDto
        {
            From = source.ToString("yyyy-MM-ddTHH:mmzzz", CultureInfo.InvariantCulture),
            To = target.ToString("yyyy-MM-ddTHH:mmzzz", CultureInfo.InvariantCulture),
            FromTimeZone = SourceZoneName(input, source, from),
            ToTimeZone = IanaName(to),
            Ambiguous = ambiguous
        };
    }

    private static UtcTimeDto TimeToUtc(
        [Description("The local time as YYYY-MM-DDTHH:mm (seconds are allowed). A time that ends with Z or an offset such as +01:00 keeps its own zone.")] string dateTime,
        [Description("The IANA time zone of the given time. Default Europe/Copenhagen (Danish time).")] string timeZone = "Europe/Copenhagen")
    {
        var zone = FindZone(timeZone);
        var input = ParseTime(dateTime);
        var instant = Resolve(input, zone, timeZone, out var ambiguous);
        return Describe(instant, zone, ambiguous, input.HasFraction);
    }

    private static UtcTimeDto TimeFromUtc(
        [Description("The UTC time as YYYY-MM-DDTHH:mm:ssZ, or a Unix timestamp in seconds (10 digits) or milliseconds (13 digits). Without Z the time is taken as UTC.")] string utcTime,
        [Description("The IANA time zone to convert to. Default Europe/Copenhagen (Danish time).")] string timeZone = "Europe/Copenhagen")
    {
        var zone = FindZone(timeZone);
        var input = ParseTime(utcTime);
        var instant = input.NeedsZone ? new DateTimeOffset(input.Local, TimeSpan.Zero) : input.Instant;
        return Describe(instant, zone, ambiguous: false, input.HasFraction);
    }

    private static UtcTimeDto Describe(DateTimeOffset instant, TimeZoneInfo zone, bool ambiguous, bool fraction)
    {
        var local = TimeZoneInfo.ConvertTime(instant, zone);
        var seconds = fraction ? "ss.FFFFFFF" : "ss";
        var zoneName = IanaName(zone);
        var summary = $"{Readable(local)} i {zoneName} ({local:zzz}) er {Readable(instant.ToUniversalTime())} UTC.";
        if (ambiguous)
        {
            summary += " Klokkeslættet findes to gange, fordi uret stilles tilbage. Normaltid er brugt.";
        }

        return new UtcTimeDto
        {
            Local = local.ToString($"yyyy-MM-ddTHH:mm:{seconds}zzz", CultureInfo.InvariantCulture),
            Utc = instant.UtcDateTime.ToString($"yyyy-MM-ddTHH:mm:{seconds}'Z'", CultureInfo.InvariantCulture),
            UnixSeconds = instant.ToUnixTimeSeconds(),
            TimeZone = zoneName,
            UtcOffset = local.ToString("zzz", CultureInfo.InvariantCulture),
            IsDaylightSavingTime = zone.IsDaylightSavingTime(local),
            Weekday = DanishHolidays.Weekday(DateOnly.FromDateTime(local.DateTime)),
            Ambiguous = ambiguous,
            Summary = summary
        };
    }

    /// <summary>Klokkeslættet med sekunder, når der er nogen.</summary>
    private static string Readable(DateTimeOffset value) =>
        value.ToString(value.Second == 0 ? "yyyy-MM-dd HH:mm" : "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private static TimeInput ParseTime(string value)
    {
        if (TimeInput.TryParse(value, out var input))
        {
            return input;
        }

        throw new ToolException(
            $"Ugyldigt tidspunkt '{value}'. Brug formatet YYYY-MM-DDTHH:mm, evt. med sekunder, Z eller en forskydning som +01:00, eller et Unix-tidsstempel i sekunder eller millisekunder.");
    }

    /// <summary>Øjeblikket for et tidspunkt. En tid uden zone hører til tidszonen, og en tid, der ikke findes, fordi uret stilles frem, afvises.</summary>
    private static DateTimeOffset Resolve(TimeInput input, TimeZoneInfo zone, string zoneName, out bool ambiguous)
    {
        var instant = input.Resolve(zone, out var exists, out ambiguous);
        if (!exists)
        {
            throw new ToolException($"{input.Local.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} findes ikke i {zoneName}, fordi uret stilles frem til sommertid.");
        }

        return instant;
    }

    /// <summary>Tidszonen, et tidspunkt kom fra: den givne for en tid uden zone, UTC for Z og Unix-tidsstempler og ellers forskydningen.</summary>
    private static string SourceZoneName(TimeInput input, DateTimeOffset source, TimeZoneInfo zone) => input.Kind switch
    {
        TimeInputKind.Local => IanaName(zone),
        TimeInputKind.Utc or TimeInputKind.Unix => "UTC",
        _ => zone.GetUtcOffset(source) == source.Offset ? IanaName(zone) : $"UTC{source.ToString("zzz", CultureInfo.InvariantCulture)}"
    };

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
