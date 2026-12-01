namespace web.ViewModels.Meetings;

/// <summary>
/// En linje i panelet Beslutninger og opgaver under optagelsen: en markering, en note eller et forslag (step 17), sorteret efter tidspunktet
/// i optagelsen. Præcis én af de tre er sat.
/// </summary>
public class MeetingTimelineEntryViewModel
{
    public MeetingMarkerViewModel? Marker { get; set; }
    public MeetingNoteViewModel? Note { get; set; }
    public MeetingSuggestionViewModel? Suggestion { get; set; }
}
