using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Meetings;

public class MeetingParticipantItemDto
{
    [Required(ErrorMessage = "Skriv deltagerens navn.")]
    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(320, ErrorMessage = "E-mailen må højst være {1} tegn.")]
    [EmailAddress(ErrorMessage = "Skriv en gyldig e-mail.")]
    public string? Email { get; set; }
}
