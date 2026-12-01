namespace api.Managers.MeetingReports.Dtos;

/// <summary>En beslutning eller et åbent spørgsmål fra modellen med kildesporene (afsnittenes start i optagelsen).</summary>
public class ReportItemDraftDto
{
    public string Text { get; set; } = string.Empty;

    /// <summary>Besluttet i mødet. Ellers foreslået af assistenten.</summary>
    public bool Decided { get; set; }

    public List<long> SourceMs { get; set; } = [];
}
