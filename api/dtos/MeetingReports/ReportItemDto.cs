namespace api.Dtos.MeetingReports;

/// <summary>En beslutning eller et åbent spørgsmål. Origin er Decided (besluttet) eller Suggested (foreslået af assistenten).</summary>
public class ReportItemDto
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;

    /// <summary>Kildesporene: hvor i optagelsen det blev sagt (ms).</summary>
    public List<long> SourceMs { get; set; } = [];

    /// <summary>Bekræftet under mødet (step 17): referatet beholder punktet, også når det laves igen.</summary>
    public bool Confirmed { get; set; }
}
