using api.Repositories.Meetings.Dtos;

namespace api.Managers.Meetings.Dtos;

public class SaveMeetingResultDto
{
    public MeetingOutcome Outcome { get; set; }
    public MeetingDto? Meeting { get; set; }
    public string? Error { get; set; }
    public string? Field { get; set; }
}
