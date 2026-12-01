namespace api.Dtos.Meetings;

public class MeetingMarkerItemDto
{
    public Guid Id { get; set; }

    /// <summary>Decision eller Task.</summary>
    public string Kind { get; set; } = string.Empty;

    public long AtMs { get; set; }
    public string? Text { get; set; }
    public DateTime CreatedAt { get; set; }
}
