using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Reminders;

/// <summary>Ny tekst, tid og gentagelse. Påmindelsen bliver aktiv igen, og gentagelsen regnes fra den nye tid.</summary>
public class UpdateRemindersRequestDto
{
    [Required(ErrorMessage = "Skriv, hvad påmindelsen handler om.")]
    [StringLength(500, ErrorMessage = "Teksten må højst være {1} tegn.")]
    public string Text { get; set; } = string.Empty;

    /// <summary>Næste gang i UTC. Skal være i fremtiden.</summary>
    [Required(ErrorMessage = "Angiv et tidspunkt.")]
    public DateTime? DueAt { get; set; }

    [AllowedValues(null, "None", "Daily", "Weekly", "Monthly", ErrorMessage = "Recurrence skal være None, Daily, Weekly eller Monthly.")]
    public string? Recurrence { get; set; }
}
