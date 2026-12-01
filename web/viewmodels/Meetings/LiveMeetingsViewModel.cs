namespace web.ViewModels.Meetings;

/// <summary>Optagelsen (siden med indikatoren, den løbende transskription og panelet Beslutninger og opgaver).</summary>
public class LiveMeetingsViewModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;

    /// <summary>ready, recording eller paused.</summary>
    public string Status { get; set; } = "ready";

    public long DurationMs { get; set; }
    public string DurationText { get; set; } = "00:00:00";
    public string AssistantName { get; set; } = string.Empty;
    public List<MeetingParticipantViewModel> Participants { get; set; } = [];
    public List<TranscriptSegmentViewModel> Segments { get; set; } = [];

    /// <summary>Markeringer, noter og forslag sorteret efter tidspunktet i optagelsen (step 17).</summary>
    public List<MeetingTimelineEntryViewModel> Timeline { get; set; } = [];

    /// <summary>Forslag under møder er slået fra under Indstillinger (step 17).</summary>
    public bool SuggestionsOff { get; set; }

    /// <summary>Hvor ofte der kommer forslag, fx "hvert andet minut".</summary>
    public string SuggestionInterval { get; set; } = string.Empty;

    /// <summary>Afviste forslag, som kun vises med Vis afviste forslag.</summary>
    public int RejectedCount { get; set; }
}
