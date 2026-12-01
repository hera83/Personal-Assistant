namespace web.ViewModels.MeetingReports;

/// <summary>Referatets og leverancernes tilstand som JSON til js/meeting-details.js, som genindlæser siden, når den ændrer sig.</summary>
public class StateMeetingReportsViewModel
{
    public string Status { get; set; } = string.Empty;
    public string Retranscription { get; set; } = string.Empty;

    /// <summary>Leverancer, der står i kø eller laves.</summary>
    public int DeliverablesWorking { get; set; }
}
