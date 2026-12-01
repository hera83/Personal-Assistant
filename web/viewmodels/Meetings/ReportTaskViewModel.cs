namespace web.ViewModels.Meetings;

/// <summary>En opgave i referatet med afkrydsning, ansvarlig, frist, oprindelse og kildespor.</summary>
public class ReportTaskViewModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public string? Initials { get; set; }

    /// <summary>Fristen på dansk, fx "1. dec. 2026".</summary>
    public string? DueText { get; set; }

    public bool IsDone { get; set; }
    public bool Decided { get; set; }
    public string OriginLabel { get; set; } = string.Empty;
    public List<ReportSourceViewModel> Sources { get; set; } = [];
}
