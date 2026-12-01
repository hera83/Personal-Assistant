using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Calendar;

/// <summary>
/// Felterne i formularerne Ny aftale og Ret aftale (views/Calendar/_Form.cshtml). Dato og klokkeslæt er lokal tid. En heldagsaftale har kun
/// datoer og ingen påmindelse.
/// </summary>
public abstract class CalendarFormViewModel
{
    public const string TimePattern = "^([01][0-9]|2[0-3]):[0-5][0-9]$";

    [Required(ErrorMessage = "Skriv en titel.")]
    [StringLength(200, ErrorMessage = "Titlen må højst være {1} tegn.")]
    [Display(Name = "Titel")]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Hele dagen")]
    public bool IsAllDay { get; set; }

    [Required(ErrorMessage = "Vælg en dato.")]
    [Display(Name = "Dato")]
    public DateOnly? StartDate { get; set; }

    [RegularExpression(TimePattern, ErrorMessage = "Skriv klokkeslættet som tt:mm.")]
    [Display(Name = "Fra")]
    public string? StartTime { get; set; }

    [RegularExpression(TimePattern, ErrorMessage = "Skriv klokkeslættet som tt:mm.")]
    [Display(Name = "Til")]
    public string? EndTime { get; set; }

    [Display(Name = "Slutdato")]
    public DateOnly? EndDate { get; set; }

    [StringLength(200, ErrorMessage = "Stedet må højst være {1} tegn.")]
    [Display(Name = "Sted")]
    public string? Location { get; set; }

    [StringLength(4000, ErrorMessage = "Beskrivelsen må højst være {1} tegn.")]
    [Display(Name = "Beskrivelse")]
    public string? Description { get; set; }

    [Display(Name = "Gentag")]
    public string Recurrence { get; set; } = "None";

    [Display(Name = "Gentag til og med")]
    public DateOnly? RecurrenceUntil { get; set; }

    /// <summary>Minutter før som tekst. Tom er ingen påmindelse.</summary>
    [Display(Name = "Påmindelse")]
    public string? ReminderMinutes { get; set; }

    /// <summary>Visningen, brugeren kom fra, så Gem og Annullér sender tilbage til den.</summary>
    public string? Visning { get; set; }

    /// <summary>Kun til visning. Fyldes igen, når formularen vises med en fejl.</summary>
    public List<OptionViewModel> RecurrenceOptions { get; set; } = [];

    public List<OptionViewModel> ReminderOptions { get; set; } = [];
}
