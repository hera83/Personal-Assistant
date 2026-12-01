namespace api.Data.Models;

/// <summary>
/// En aftale i brugerens kalender (step 21). En aftale med klokkeslæt har StartsAt og EndsAt i UTC. En heldagsaftale har StartDate og EndDate
/// (sidste dag, med) og intet klokkeslæt. En gentagelse regnes i dansk tid ud fra første gang, så en ugentlig aftale kl. 9 ligger kl. 9 hele året.
/// Aflyste forekomster står som datoer i CancelledDates, og rettelser gælder hele serien. RangeStart og RangeEnd er til opslag. Bruger-ejet.
/// </summary>
public class CalendarEvent : EntityBase
{
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Location { get; set; }
    public bool IsAllDay { get; set; }

    /// <summary>Første gang (UTC), kun for aftaler med klokkeslæt.</summary>
    public DateTime? StartsAt { get; set; }

    public DateTime? EndsAt { get; set; }

    /// <summary>Første dag, kun for heldagsaftaler.</summary>
    public DateOnly? StartDate { get; set; }

    /// <summary>Sidste dag (med), kun for heldagsaftaler.</summary>
    public DateOnly? EndDate { get; set; }

    public CalendarRecurrence Recurrence { get; set; }

    /// <summary>Den sidste dato (dansk tid, med), en gentaget aftale kan begynde. null = uden slut.</summary>
    public DateOnly? RecurrenceUntil { get; set; }

    /// <summary>Datoerne (dansk tid), hvor en forekomst af en gentaget aftale er aflyst.</summary>
    public List<DateOnly> CancelledDates { get; set; } = [];

    /// <summary>Påmindelse så mange minutter før. null = ingen.</summary>
    public int? ReminderMinutes { get; set; }

    public CalendarEventSource Source { get; set; }

    /// <summary>Hvornår aftalen tidligst begynder (UTC). Til opslag.</summary>
    public DateTime RangeStart { get; set; }

    /// <summary>Hvornår aftalen senest slutter (UTC), eller null for en gentagelse uden slut. Til opslag.</summary>
    public DateTime? RangeEnd { get; set; }
}
