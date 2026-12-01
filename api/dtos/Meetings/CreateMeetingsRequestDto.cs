using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Meetings;

public class CreateMeetingsRequestDto
{
    [Required(ErrorMessage = "Skriv mødets titel.")]
    [StringLength(200, ErrorMessage = "Titlen må højst være {1} tegn.")]
    public string Title { get; set; } = string.Empty;

    [MaxLength(50, ErrorMessage = "Højst {1} deltagere.")]
    public List<MeetingParticipantItemDto> Participants { get; set; } = [];

    /// <summary>Brugeren har bekræftet, at deltagerne er informeret om optagelsen, og at den gemmes, indtil den slettes.</summary>
    public bool ConsentConfirmed { get; set; }

    /// <summary>Projektet, mødet hører til (step 18), eller null.</summary>
    public Guid? ProjectId { get; set; }
}
