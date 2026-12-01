namespace api.Data.Models;

/// <summary>Et afsnit af et mødes transskription med tidspunkterne i optagelsen (step 15).</summary>
public class TranscriptSegment : EntityBase
{
    public Guid MeetingId { get; set; }
    public Guid UserId { get; set; }
    public long StartMs { get; set; }
    public long EndMs { get; set; }
    public string Text { get; set; } = string.Empty;
    public TranscriptSpeaker Speaker { get; set; } = TranscriptSpeaker.Participant;
}
