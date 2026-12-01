namespace api.Dtos.Meetings;

/// <summary>Et møde i listen eller oversigten over mødelyd.</summary>
public class MeetingItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;

    /// <summary>Ready, Recording, Paused eller Stopped.</summary>
    public string Status { get; set; } = string.Empty;

    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public long DurationMs { get; set; }
    public int ParticipantCount { get; set; }
    public MeetingAudioItemDto? Audio { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>Referatets status (step 16): AwaitingDecision, Pending, Generating, Ready, Failed eller Empty, eller null uden referat.</summary>
    public string? ReportStatus { get; set; }

    /// <summary>Brugeren har gennemset referatet.</summary>
    public bool ReportReviewed { get; set; }

    /// <summary>Projektet, mødet hører til (step 18), eller null.</summary>
    public Guid? ProjectId { get; set; }
}
