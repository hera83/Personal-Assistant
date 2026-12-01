using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Meetings;

public class UpdateMeetingsRequestDto
{
    [Required(ErrorMessage = "Skriv mødets titel.")]
    [StringLength(200, ErrorMessage = "Titlen må højst være {1} tegn.")]
    public string Title { get; set; } = string.Empty;

    [MaxLength(50, ErrorMessage = "Højst {1} deltagere.")]
    public List<MeetingParticipantItemDto> Participants { get; set; } = [];

    /// <summary>Projektet, mødet hører til (step 18), eller null.</summary>
    public Guid? ProjectId { get; set; }
}
