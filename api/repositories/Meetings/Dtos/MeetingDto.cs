using api.Data.Models;

namespace api.Repositories.Meetings.Dtos;

/// <summary>Et møde med deltagere, noter og markeringer.</summary>
public class MeetingDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public MeetingStatus Status { get; set; }
    public DateTime ConsentConfirmedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public long DurationMs { get; set; }
    public Guid? FolderId { get; set; }
    public Guid? AudioFileId { get; set; }
    public Guid? TranscriptFileId { get; set; }
    public string? RecordingPath { get; set; }
    public RetranscriptionStatus RetranscriptionStatus { get; set; }
    public DateTime? RetranscribedAt { get; set; }
    public string? RetranscriptionError { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<MeetingParticipantDto> Participants { get; set; } = [];
    public List<MeetingNoteDto> Notes { get; set; } = [];
    public List<MeetingMarkerDto> Markers { get; set; } = [];

    /// <summary>Projektet, mødet hører til (step 18), eller null. Kalderen har tjekket, at det er brugerens.</summary>
    public Guid? ProjectId { get; set; }
}
