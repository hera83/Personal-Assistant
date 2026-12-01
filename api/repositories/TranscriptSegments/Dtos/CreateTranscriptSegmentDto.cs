using api.Data.Models;

namespace api.Repositories.TranscriptSegments.Dtos;

public class CreateTranscriptSegmentDto
{
    public Guid MeetingId { get; set; }
    public long StartMs { get; set; }
    public long EndMs { get; set; }
    public string Text { get; set; } = string.Empty;
    public TranscriptSpeaker Speaker { get; set; } = TranscriptSpeaker.Participant;
}
