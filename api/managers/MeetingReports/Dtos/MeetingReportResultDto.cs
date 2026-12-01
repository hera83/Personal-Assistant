namespace api.Managers.MeetingReports.Dtos;

/// <summary>Udfaldet og fejlen på dansk, når den ikke er Success.</summary>
public class MeetingReportResultDto
{
    public MeetingReportOutcome Outcome { get; set; }
    public string? Error { get; set; }

    public static MeetingReportResultDto Success() => new() { Outcome = MeetingReportOutcome.Success };

    public static MeetingReportResultDto Fail(MeetingReportOutcome outcome, string error) => new() { Outcome = outcome, Error = error };
}
