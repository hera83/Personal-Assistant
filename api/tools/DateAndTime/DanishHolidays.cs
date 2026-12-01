using System.Globalization;
using api.Tools.DateAndTime.Dtos;

namespace api.Tools.DateAndTime;

/// <summary>Danske helligdage og faste fridage. Ren hjælper.</summary>
public static class DanishHolidays
{
    public const int MinYear = 1900;
    public const int MaxYear = 2200;

    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    /// <summary>Påskedag efter den gregorianske kalender (Meeus/Jones/Butcher).</summary>
    public static DateOnly EasterSunday(int year)
    {
        var a = year % 19;
        var b = year / 100;
        var c = year % 100;
        var d = b / 4;
        var e = b % 4;
        var f = (b + 8) / 25;
        var g = (b - f + 1) / 3;
        var h = (19 * a + b - d - g + 15) % 30;
        var i = c / 4;
        var k = c % 4;
        var l = (32 + 2 * e + 2 * i - h - k) % 7;
        var m = (a + 11 * h + 22 * l) / 451;
        var month = (h + l - 7 * m + 114) / 31;
        var day = (h + l - 7 * m + 114) % 31 + 1;
        return new DateOnly(year, month, day);
    }

    /// <summary>
    /// Årets helligdage og faste fridage. Store bededag er afskaffet fra 2024. Grundlovsdag, juleaftensdag og nytårsaftensdag er fridage
    /// efter tradition eller overenskomst, ikke helligdage.
    /// </summary>
    public static List<HolidayDto> For(int year)
    {
        if (year is < MinYear or > MaxYear)
        {
            throw new ToolException($"Året skal ligge mellem {MinYear} og {MaxYear}.");
        }

        var easter = EasterSunday(year);
        var days = new List<(DateOnly Date, string Name, bool Public)>
        {
            (new DateOnly(year, 1, 1), "Nytårsdag", true),
            (easter.AddDays(-3), "Skærtorsdag", true),
            (easter.AddDays(-2), "Langfredag", true),
            (easter, "Påskedag", true),
            (easter.AddDays(1), "2. påskedag", true),
            (easter.AddDays(39), "Kristi himmelfartsdag", true),
            (easter.AddDays(49), "Pinsedag", true),
            (easter.AddDays(50), "2. pinsedag", true),
            (new DateOnly(year, 6, 5), "Grundlovsdag", false),
            (new DateOnly(year, 12, 24), "Juleaftensdag", false),
            (new DateOnly(year, 12, 25), "Juledag", true),
            (new DateOnly(year, 12, 26), "2. juledag", true),
            (new DateOnly(year, 12, 31), "Nytårsaftensdag", false)
        };

        if (year <= 2023)
        {
            days.Add((easter.AddDays(26), "Store bededag", true));
        }

        return days.OrderBy(x => x.Date).Select(x => new HolidayDto
        {
            Date = x.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Name = x.Name,
            Weekday = Weekday(x.Date),
            IsPublicHoliday = x.Public
        }).ToList();
    }

    /// <summary>Helligdagen eller fridagen på datoen, eller null.</summary>
    public static HolidayDto? Find(DateOnly date) =>
        date.Year is < MinYear or > MaxYear ? null : For(date.Year).FirstOrDefault(x => x.Date == date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

    public static string Weekday(DateOnly date) => Danish.DateTimeFormat.GetDayName(date.DayOfWeek);
}
