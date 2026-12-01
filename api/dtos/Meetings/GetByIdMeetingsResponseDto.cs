namespace api.Dtos.Meetings;

/// <summary>Et møde med deltagere, noter, markeringer, transskription og lyd.</summary>
public class GetByIdMeetingsResponseDto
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

    /// <summary>Mappens sti i dokumenterne, fx "Møder/2026-11-26 Projektmøde".</summary>
    public string? FolderPath { get; set; }

    public Guid? TranscriptFileId { get; set; }
    public MeetingAudioItemDto? Audio { get; set; }
    public List<MeetingParticipantItemDto> Participants { get; set; } = [];
    public List<MeetingNoteItemDto> Notes { get; set; } = [];
    public List<MeetingMarkerItemDto> Markers { get; set; } = [];
    public List<TranscriptSegmentItemDto> Segments { get; set; } = [];

    /// <summary>Projektet, mødet hører til (step 18), eller null.</summary>
    public Guid? ProjectId { get; set; }
}
