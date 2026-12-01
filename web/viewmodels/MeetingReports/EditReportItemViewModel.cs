using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.MeetingReports;

/// <summary>Et punkt i formularen. En tom tekst eller Slet fjerner punktet. Kildesporene følger med uændret.</summary>
public class EditReportItemViewModel
{
    [StringLength(1000, ErrorMessage = "Et punkt må højst være {1} tegn.")]
    [Display(Name = "Tekst")]
    public string? Text { get; set; }

    [Display(Name = "Oprindelse")]
    public string Origin { get; set; } = "Decided";

    /// <summary>Kildesporene i ms, kommasepareret.</summary>
    public string? SourceMs { get; set; }

    /// <summary>Tidspunkterne til visning, fx "00:12:05".</summary>
    public string? SourceText { get; set; }

    /// <summary>Bekræftet under mødet (step 17). Referatet beholder punktet, også når det laves igen, så længe det står som besluttet.</summary>
    public bool Confirmed { get; set; }

    [Display(Name = "Slet")]
    public bool Delete { get; set; }
}
