namespace api.Managers.Meetings.Dtos;

/// <summary>Et møde fra Find møde: titlen, tidspunktet og det sted i transskriptionen, der passer bedst.</summary>
public class MeetingFoundDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime? StartedAt { get; set; }
    public long DurationMs { get; set; }
    public string? Excerpt { get; set; }
    public long? ExcerptAtMs { get; set; }
}
