using api.Data.Models;

namespace api.Repositories.Meetings.Dtos;

public class MeetingMarkerDto
{
    public Guid Id { get; set; }
    public MeetingMarkerKind Kind { get; set; }
    public long AtMs { get; set; }
    public string? Text { get; set; }
    public DateTime CreatedAt { get; set; }
}
