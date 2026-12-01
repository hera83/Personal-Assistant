namespace api.Tools.MeetingReportReading.Dtos;

/// <summary>Referatet til modellen. Status: ready, in_progress, awaiting_user, failed, empty eller recording.</summary>
public class MeetingReportTextDto
{
    public Guid MeetingId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Started { get; set; }
    public string Status { get; set; } = string.Empty;

    /// <summary>Brugeren har ikke gennemset referatet endnu.</summary>
    public bool Draft { get; set; }

    public string? Summary { get; set; }
    public List<string> KeyPoints { get; set; } = [];
    public List<ReportPointDto> Decisions { get; set; } = [];
    public List<ReportTaskDto> Tasks { get; set; } = [];
    public List<string> OpenQuestions { get; set; } = [];
    public string? Note { get; set; }
}
