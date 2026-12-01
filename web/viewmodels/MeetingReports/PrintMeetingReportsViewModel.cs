namespace web.ViewModels.MeetingReports;

/// <summary>Den printvenlige side: referatet som Markdown, som js/report-print.js viser renset og browseren kan gemme som PDF.</summary>
public class PrintMeetingReportsViewModel
{
    public Guid MeetingId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Markdown { get; set; } = string.Empty;
}
