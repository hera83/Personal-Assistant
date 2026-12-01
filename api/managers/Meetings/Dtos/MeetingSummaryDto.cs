using api.Data.Models;

namespace api.Managers.Meetings.Dtos;

/// <summary>Et møde i listen med lydens størrelse.</summary>
public class MeetingSummaryDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public MeetingStatus Status { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public long DurationMs { get; set; }
    public int ParticipantCount { get; set; }
    public MeetingAudioDto? Audio { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>Referatets status (step 16), eller null uden referat.</summary>
    public MeetingReportStatus? ReportStatus { get; set; }

    /// <summary>Brugeren har gennemset referatet.</summary>
    public bool ReportReviewed { get; set; }

    /// <summary>Projektet, mødet hører til (step 18), eller null.</summary>
    public Guid? ProjectId { get; set; }
}
