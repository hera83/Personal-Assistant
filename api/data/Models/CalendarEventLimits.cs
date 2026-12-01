namespace api.Data.Models;

/// <summary>Grænserne for en aftale (step 21), som databasen, endpoints og værktøjerne bruger.</summary>
public static class CalendarEventLimits
{
    public const int MaxTitleChars = 200;
    public const int MaxDescriptionChars = 4000;
    public const int MaxLocationChars = 200;

    /// <summary>Den tidligste påmindelse før en aftale (en uge).</summary>
    public const int MaxReminderMinutes = 7 * 24 * 60;

    /// <summary>Påmindelsen til en ny aftale med klokkeslæt, når intet andet er valgt.</summary>
    public const int DefaultReminderMinutes = 15;

    /// <summary>Den længste heldagsaftale (dage, med første og sidste).</summary>
    public const int MaxAllDayDays = 366;

    /// <summary>Den længste periode, forekomsterne kan hentes for på én gang.</summary>
    public const int MaxRangeDays = 100;

    /// <summary>Den længste aftale med klokkeslæt. Længere perioder er heldagsaftaler.</summary>
    public static readonly TimeSpan MaxDuration = TimeSpan.FromDays(14);

    /// <summary>Så længe efter starten kan en påmindelse stadig komme, så en påmindelse, når aftalen begynder, når at komme med jobbet.</summary>
    public static readonly TimeSpan ReminderGrace = TimeSpan.FromMinutes(1);

    /// <summary>Datoerne i en aftale ligger mellem disse år.</summary>
    public const int MinYear = 1900;

    public const int MaxYear = 2200;

    /// <summary>En periode, der slås op, ligger mellem disse år, så gentagelser aldrig regnes ud over kalenderens sidste år.</summary>
    public const int MinQueryYear = 1800;

    public const int MaxQueryYear = 2300;
}
