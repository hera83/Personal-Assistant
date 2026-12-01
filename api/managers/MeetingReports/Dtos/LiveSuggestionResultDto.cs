namespace api.Managers.MeetingReports.Dtos;

/// <summary>Udfaldet af at bekræfte, rette eller afvise et forslag under mødet (step 17), og forslaget bagefter.</summary>
public class LiveSuggestionResultDto
{
    public MeetingReportOutcome Outcome { get; set; }
    public string? Error { get; set; }
    public LiveSuggestionDto? Suggestion { get; set; }

    public static LiveSuggestionResultDto Fail(MeetingReportOutcome outcome, string error) => new() { Outcome = outcome, Error = error };
}
