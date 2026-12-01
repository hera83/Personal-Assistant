namespace api.Data.Models;

/// <summary>Et hovedpunkt, en beslutning eller et åbent spørgsmål i et referat med kildesporene (tidspunkter i optagelsen).</summary>
public class MeetingReportItem : EntityBase
{
    public Guid MeetingReportId { get; set; }
    public MeetingReportItemKind Kind { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>Besluttet i mødet eller foreslået af assistenten (step 16, Beslutninger). Bruges ikke for hovedpunkter.</summary>
    public MeetingItemOrigin Origin { get; set; } = MeetingItemOrigin.Suggested;

    /// <summary>Hvor i optagelsen det blev sagt (starten af afsnittene i transskriptionen), højst 3.</summary>
    public List<long> SourceMs { get; set; } = [];

    public int Ordinal { get; set; }

    /// <summary>Et forslag under mødet (step 17): foreslået, bekræftet eller afvist. null for punkter fra referatet selv.</summary>
    public LiveSuggestionStatus? LiveStatus { get; set; }
}
