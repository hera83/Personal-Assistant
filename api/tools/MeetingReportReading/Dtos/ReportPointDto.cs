namespace api.Tools.MeetingReportReading.Dtos;

public class ReportPointDto
{
    public string Text { get; set; } = string.Empty;

    /// <summary>true: besluttet i mødet. false: foreslået af assistenten.</summary>
    public bool Decided { get; set; }

    /// <summary>Hvor i mødet det blev sagt, fx "00:12:05".</summary>
    public List<string> Times { get; set; } = [];
}
