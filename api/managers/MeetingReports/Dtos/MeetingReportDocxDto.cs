namespace api.Managers.MeetingReports.Dtos;

/// <summary>Referatet som Word (step 25): filnavnet, fx "Referat – Projektmøde.docx", og indholdet.</summary>
public class MeetingReportDocxDto
{
    public string FileName { get; set; } = string.Empty;
    public byte[] Content { get; set; } = [];
}
