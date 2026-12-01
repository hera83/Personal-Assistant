namespace api.Managers.Meetings.Dtos;

public class StopRecordingResultDto
{
    public MeetingOutcome Outcome { get; set; }
    public long DurationMs { get; set; }
    public Guid? AudioFileId { get; set; }
    public Guid? TranscriptFileId { get; set; }
}
