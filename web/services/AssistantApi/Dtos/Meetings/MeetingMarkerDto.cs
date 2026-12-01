namespace web.Services.AssistantApi.Dtos.Meetings;

public class MeetingMarkerDto
{
    public Guid Id { get; set; }

    /// <summary>Decision eller Task (MeetingMarkerKinds).</summary>
    public string Kind { get; set; } = string.Empty;

    public long AtMs { get; set; }
    public string? Text { get; set; }
    public DateTime CreatedAt { get; set; }
}
