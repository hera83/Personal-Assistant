using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Reminders;

/// <summary>Udsæt: næste gang i UTC. Gentagelsen regnes stadig fra første gang.</summary>
public class SnoozeRemindersRequestDto
{
    [Required(ErrorMessage = "Angiv et tidspunkt.")]
    public DateTime? DueAt { get; set; }
}
