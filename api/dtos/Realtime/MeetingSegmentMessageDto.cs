namespace api.Dtos.Realtime;

/// <summary>Et nyt afsnit i mødets transskription (step 15).</summary>
public class MeetingSegmentMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.MeetingSegment;
    public Guid MeetingId { get; set; }
    public Guid SegmentId { get; set; }
    public long StartMs { get; set; }
    public long EndMs { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>participant eller assistant.</summary>
    public string Speaker { get; set; } = string.Empty;
}
