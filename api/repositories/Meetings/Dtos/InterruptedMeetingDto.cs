namespace api.Repositories.Meetings.Dtos;

/// <summary>Et møde, der stadig optager eller holder pause (på tværs af brugere), fx efter en genstart.</summary>
public class InterruptedMeetingDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string? RecordingPath { get; set; }
    public long DurationMs { get; set; }
}
