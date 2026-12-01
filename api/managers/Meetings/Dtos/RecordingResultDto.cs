using api.Data.Models;
using api.Infrastructure.Meetings;

namespace api.Managers.Meetings.Dtos;

/// <summary>Udfaldet af start, pause og videre: status, længden og den ytring, en pause afsluttede (skal transskriberes).</summary>
public class RecordingResultDto
{
    public MeetingOutcome Outcome { get; set; }
    public MeetingStatus Status { get; set; }
    public long DurationMs { get; set; }
    public MeetingAudioSegment? PendingSegment { get; set; }

    /// <summary>Optagelsen kørte allerede (fx efter en tabt forbindelse eller fra en anden fane).</summary>
    public bool AlreadyRecording { get; set; }
}
