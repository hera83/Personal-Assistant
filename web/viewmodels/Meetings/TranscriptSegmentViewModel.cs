namespace web.ViewModels.Meetings;

/// <summary>Et afsnit i transskriptionen med tidspunktet i optagelsen.</summary>
public class TranscriptSegmentViewModel
{
    public long StartMs { get; set; }

    /// <summary>Fx "00:12:05".</summary>
    public string Timestamp { get; set; } = string.Empty;

    /// <summary>Sekunder i optagelsen med punktum, til afspilleren (data-seek).</summary>
    public string Seconds { get; set; } = "0";

    public string Text { get; set; } = string.Empty;

    /// <summary>Assistentens navn foran et svar, ellers null.</summary>
    public string? Speaker { get; set; }
}
