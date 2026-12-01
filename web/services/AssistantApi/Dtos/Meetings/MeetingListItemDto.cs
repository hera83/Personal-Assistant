namespace web.Services.AssistantApi.Dtos.Meetings;

/// <summary>Et møde i listen og i oversigten over mødelyd.</summary>
public class MeetingListItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public long DurationMs { get; set; }
    public int ParticipantCount { get; set; }
    public MeetingAudioDto? Audio { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>Referatets status (step 16), eller null uden referat.</summary>
    public string? ReportStatus { get; set; }

    public bool ReportReviewed { get; set; }

    /// <summary>Projektet, mødet hører til (step 18), eller null.</summary>
    public Guid? ProjectId { get; set; }
}
