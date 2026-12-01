using System.ComponentModel.DataAnnotations;

namespace api.Dtos.MeetingReports;

public class UpdateSummaryMeetingReportsRequestDto
{
    [Required(ErrorMessage = "Skriv et resumé.")]
    [StringLength(4000, ErrorMessage = "Resuméet må højst være {1} tegn.")]
    public string Summary { get; set; } = string.Empty;

    [MaxLength(10, ErrorMessage = "Der må højst være {1} hovedpunkter.")]
    public List<string> KeyPoints { get; set; } = [];
}
