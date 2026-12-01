using System.Globalization;
using api.Data.Models;
using api.Managers.Notifications;

namespace api.Tools.ReminderCreating;

/// <summary>Fælles for værktøjerne til påmindelser (ren hjælper): tidspunkter i dansk tid, gentagelser og tekster til bekræftelseskortet.</summary>
public static class ReminderToolTexts
{
    /// <summary>Tidspunkter til og fra modellen i dansk tid.</summary>
    public const string LocalFormat = "yyyy-MM-ddTHH:mm";

    private static readonly string[] AcceptedFormats = [LocalFormat, "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH.mm"];
    private static readonly CultureInfo DanishCulture = CultureInfo.GetCultureInfo("da-DK");

    public static bool TryParseLocal(string? value, out DateTime local) =>
        DateTime.TryParseExact(value?.Trim(), AcceptedFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out local);

    /// <summary>Til modellen: "2026-11-27T14:30" i dansk tid.</summary>
    public static string Local(DateTime utc, TimeZoneInfo zone) =>
        ReminderSchedule.ToLocal(utc, zone).ToString(LocalFormat, CultureInfo.InvariantCulture);

    /// <summary>Til modellen: ugedagen på dansk.</summary>
    public static string Weekday(DateTime utc, TimeZoneInfo zone) =>
        DanishCulture.DateTimeFormat.GetDayName(ReminderSchedule.ToLocal(utc, zone).DayOfWeek);

    /// <summary>Til brugeren: "fredag 27. november kl. 14.30".</summary>
    public static string DanishText(DateTime local) => local.ToString("dddd d. MMMM 'kl.' HH.mm", DanishCulture);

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
