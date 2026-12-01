using System.ComponentModel.DataAnnotations;

namespace api.Dtos.MeetingReports;

public class ReportItemInputDto
{
    [Required(ErrorMessage = "Skriv punktet.")]
    [StringLength(1000, ErrorMessage = "Et punkt må højst være {1} tegn.")]
    public string Text { get; set; } = string.Empty;

    [AllowedValues("Decided", "Suggested", ErrorMessage = "Origin skal være Decided eller Suggested.")]
    public string Origin { get; set; } = "Suggested";

    /// <summary>Kildesporene følger punktet uændret (højst 3).</summary>
    [MaxLength(3, ErrorMessage = "Højst {1} kildespor.")]
    public List<long> SourceMs { get; set; } = [];

    /// <summary>Bekræftet under mødet (step 17): referatet beholder punktet, også når det laves igen.</summary>
    public bool Confirmed { get; set; }
}
