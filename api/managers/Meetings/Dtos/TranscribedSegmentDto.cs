using api.Repositories.TranscriptSegments.Dtos;

namespace api.Managers.Meetings.Dtos;

/// <summary>En transskriberet ytring og spørgsmålet til assistenten, når nogen sagde dens navn.</summary>
public class TranscribedSegmentDto
{
    public MeetingTranscriptionOutcome Outcome { get; set; }
    public TranscriptSegmentDto? Segment { get; set; }
    public string? WakeQuestion { get; set; }
}
