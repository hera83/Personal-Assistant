namespace api.Dtos.Meetings;

public class TranscriptSegmentItemDto
{
    public Guid Id { get; set; }
    public long StartMs { get; set; }
    public long EndMs { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>Participant eller Assistant.</summary>
    public string Speaker { get; set; } = string.Empty;
}
