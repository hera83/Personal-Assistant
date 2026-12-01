namespace web.Services.AssistantApi.Dtos.MeetingReports;

public class ReportItemInputDto
{
    public string Text { get; set; } = string.Empty;
    public string Origin { get; set; } = "Suggested";
    public List<long> SourceMs { get; set; } = [];

    /// <summary>Bekræftet under mødet (step 17): referatet beholder punktet, også når det laves igen.</summary>
    public bool Confirmed { get; set; }
}
