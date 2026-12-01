namespace web.Services.AssistantApi.Dtos.Meetings;

/// <summary>Et møde med deltagere, noter, markeringer, transskription og lyd.</summary>
public class MeetingDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime ConsentConfirmedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public long DurationMs { get; set; }

    /// <summary>Optagelsen kører på serveren lige nu, også når forbindelsen er faldet.</summary>
    public bool Live { get; set; }

    public Guid? FolderId { get; set; }
    public string? FolderPath { get; set; }
    public Guid? TranscriptFileId { get; set; }
    public MeetingAudioDto? Audio { get; set; }
    public List<MeetingParticipantDto> Participants { get; set; } = [];
    public List<MeetingNoteDto> Notes { get; set; } = [];
    public List<MeetingMarkerDto> Markers { get; set; } = [];
    public List<TranscriptSegmentDto> Segments { get; set; } = [];

    /// <summary>Projektet, mødet hører til (step 18), eller null.</summary>
    public Guid? ProjectId { get; set; }
}
