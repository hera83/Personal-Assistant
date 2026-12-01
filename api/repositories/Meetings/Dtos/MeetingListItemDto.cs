using api.Data.Models;

namespace api.Repositories.Meetings.Dtos;

/// <summary>Et møde i listen, nyeste først.</summary>
public class MeetingListItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public MeetingStatus Status { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public long DurationMs { get; set; }
    public Guid? FolderId { get; set; }
    public Guid? AudioFileId { get; set; }
    public int ParticipantCount { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>Referatets status (step 16), eller null uden referat.</summary>
    public MeetingReportStatus? ReportStatus { get; set; }

    /// <summary>Brugeren har gennemset referatet.</summary>
    public bool ReportReviewed { get; set; }

    /// <summary>Projektet, mødet hører til (step 18), eller null. Kalderen har tjekket, at det er brugerens.</summary>
    public Guid? ProjectId { get; set; }
}
