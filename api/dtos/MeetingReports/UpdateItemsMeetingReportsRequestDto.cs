using System.ComponentModel.DataAnnotations;

namespace api.Dtos.MeetingReports;

/// <summary>Alle beslutninger (Decision) eller alle åbne spørgsmål (OpenQuestion) i den rækkefølge, de skal stå i.</summary>
public class UpdateItemsMeetingReportsRequestDto
{
    [AllowedValues("Decision", "OpenQuestion", ErrorMessage = "Kind skal være Decision eller OpenQuestion.")]
    public string Kind { get; set; } = string.Empty;

    [MaxLength(40, ErrorMessage = "Der må højst være {1} punkter.")]
    public List<ReportItemInputDto> Items { get; set; } = [];
}
