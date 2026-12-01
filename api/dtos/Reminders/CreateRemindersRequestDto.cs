using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Reminders;

public class CreateRemindersRequestDto
{
    [Required(ErrorMessage = "Skriv, hvad påmindelsen handler om.")]
    [StringLength(500, ErrorMessage = "Teksten må højst være {1} tegn.")]
    public string Text { get; set; } = string.Empty;

    /// <summary>Første gang i UTC. Skal være i fremtiden.</summary>
    [Required(ErrorMessage = "Angiv et tidspunkt.")]
    public DateTime? DueAt { get; set; }

    [AllowedValues(null, "None", "Daily", "Weekly", "Monthly", ErrorMessage = "Recurrence skal være None, Daily, Weekly eller Monthly.")]
    public string? Recurrence { get; set; }
}
