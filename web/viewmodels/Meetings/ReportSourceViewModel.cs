namespace web.ViewModels.Meetings;

/// <summary>Et kildespor: tidspunktet i optagelsen, som afspilleren springer til.</summary>
public class ReportSourceViewModel
{
    public string Timestamp { get; set; } = string.Empty;

    /// <summary>Sekunder med punktum som decimaltegn (data-seek).</summary>
    public string Seconds { get; set; } = string.Empty;
}
