namespace api.Data.Models;

/// <summary>Et tidspunkt i optagelsen, brugeren har markeret som en beslutning eller en opgave.</summary>
public class MeetingMarker : EntityBase
{
    public Guid MeetingId { get; set; }
    public MeetingMarkerKind Kind { get; set; }
    public long AtMs { get; set; }
    public string? Text { get; set; }
}
