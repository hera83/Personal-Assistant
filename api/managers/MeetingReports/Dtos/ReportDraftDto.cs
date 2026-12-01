namespace api.Managers.MeetingReports.Dtos;

/// <summary>Referatet, som modellen svarede, efter tolkning og tjek (MeetingReportPrompts.ParseReport).</summary>
public class ReportDraftDto
{
    public string Summary { get; set; } = string.Empty;
    public List<string> KeyPoints { get; set; } = [];
    public List<ReportItemDraftDto> Decisions { get; set; } = [];
    public List<TaskDraftDto> Tasks { get; set; } = [];
    public List<ReportItemDraftDto> OpenQuestions { get; set; } = [];
}
