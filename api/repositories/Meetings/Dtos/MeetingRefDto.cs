namespace api.Repositories.Meetings.Dtos;

/// <summary>Et møde og dets ejer (på tværs af brugere) til baggrundsjob, fx Transskribér igen og hukommelsen.</summary>
public class MeetingRefDto
{
    public Guid MeetingId { get; set; }
    public Guid UserId { get; set; }
}
