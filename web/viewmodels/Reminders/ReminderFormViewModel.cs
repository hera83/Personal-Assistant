using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Reminders;

/// <summary>Felterne i formularerne Ny påmindelse og Ret påmindelse (views/Reminders/_Form.cshtml). Dato og klokkeslæt er lokal tid.</summary>
public abstract class ReminderFormViewModel
{
    [Required(ErrorMessage = "Skriv, hvad du vil mindes om.")]
    [StringLength(500, ErrorMessage = "Teksten må højst være {1} tegn.")]
    [Display(Name = "Hvad vil du mindes om?")]
    public string Text { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vælg en dato.")]
    [Display(Name = "Dato")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "Vælg et klokkeslæt.")]
    [RegularExpression("^([01][0-9]|2[0-3]):[0-5][0-9]$", ErrorMessage = "Skriv klokkeslættet som tt:mm.")]
    [Display(Name = "Klokkeslæt")]
    public string? Time { get; set; }

    [Display(Name = "Gentag")]
    public string Recurrence { get; set; } = "None";

    /// <summary>Kun til visning. Fyldes igen, når formularen vises med en fejl.</summary>
    public List<RecurrenceOptionViewModel> RecurrenceOptions { get; set; } = [];
}
