namespace api.Repositories.TranscriptSegments.Dtos;

/// <summary>Et møde, hvor transskriptionen indeholder søgeordene: det afsnit, der passer bedst, og antallet af ord, der passer.</summary>
public class TranscriptHitDto
{
    public Guid MeetingId { get; set; }
    public long StartMs { get; set; }
    public string Text { get; set; } = string.Empty;
    public int Score { get; set; }
}
