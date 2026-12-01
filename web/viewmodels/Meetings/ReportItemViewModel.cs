namespace web.ViewModels.Meetings;

/// <summary>En beslutning eller et åbent spørgsmål med oprindelse og kildespor.</summary>
public class ReportItemViewModel
{
    public string Text { get; set; } = string.Empty;
    public bool Decided { get; set; }

    /// <summary>"Besluttet" eller "Foreslået af Mette".</summary>
    public string OriginLabel { get; set; } = string.Empty;

    public List<ReportSourceViewModel> Sources { get; set; } = [];
}
