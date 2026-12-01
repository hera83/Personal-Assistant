using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Calendar;

/// <summary>
/// Felterne i en aftale (Create og Update). En aftale med klokkeslæt har startsAt og endsAt (UTC). En heldagsaftale har isAllDay, startDate og
/// endDate (sidste dag). Resten af reglerne (fx at aftalen slutter, efter den begynder) tjekkes med CalendarEventRules.
/// </summary>
public abstract class CalendarEventRequestDto
{
    [Required(ErrorMessage = "Skriv en titel.")]
    [StringLength(200, ErrorMessage = "Titlen må højst være {1} tegn.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(4000, ErrorMessage = "Beskrivelsen må højst være {1} tegn.")]
    public string? Description { get; set; }

    [StringLength(200, ErrorMessage = "Stedet må højst være {1} tegn.")]
    public string? Location { get; set; }

    public bool IsAllDay { get; set; }

    /// <summary>Første gang i UTC (aftaler med klokkeslæt).</summary>
    public DateTime? StartsAt { get; set; }

    public DateTime? EndsAt { get; set; }

    /// <summary>Første dag (heldagsaftaler).</summary>
    public DateOnly? StartDate { get; set; }

    /// <summary>Sidste dag, med (heldagsaftaler).</summary>
    public DateOnly? EndDate { get; set; }

    [AllowedValues(null, "None", "Daily", "Weekly", "Monthly", "Yearly", ErrorMessage = "Recurrence skal være None, Daily, Weekly, Monthly eller Yearly.")]
    public string? Recurrence { get; set; }

    /// <summary>Den sidste dato (dansk tid, med), en gentaget aftale kan begynde. Tom = uden slut.</summary>
    public DateOnly? RecurrenceUntil { get; set; }

    /// <summary>Påmindelse så mange minutter før (0-10080). Tom = ingen.</summary>
    public int? ReminderMinutes { get; set; }
}
