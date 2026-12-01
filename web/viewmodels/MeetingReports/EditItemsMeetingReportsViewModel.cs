using Microsoft.AspNetCore.Mvc.Rendering;

namespace web.ViewModels.MeetingReports;

/// <summary>Ret beslutningerne (Decision) eller de åbne spørgsmål (OpenQuestion): én række pr. punkt og tre tomme til nye.</summary>
public class EditItemsMeetingReportsViewModel
{
    public Guid MeetingId { get; set; }
    public string MeetingTitle { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;

    /// <summary>"Beslutninger" eller "Åbne spørgsmål".</summary>
    public string Heading { get; set; } = string.Empty;

    /// <summary>Beslutninger har besluttet eller foreslået. Åbne spørgsmål har ikke.</summary>
    public bool HasOrigin { get; set; }

    public List<EditReportItemViewModel> Items { get; set; } = [];
    public List<SelectListItem> OriginOptions { get; set; } = [];
}
