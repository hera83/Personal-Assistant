namespace web.ViewModels.Meetings;

/// <summary>Svaret på Bekræft, Ret og Afvis (JSON til js/meeting.js): forslaget, som det er nu, eller fejlen, der kan vises på siden.</summary>
public class SuggestionResultMeetingsViewModel
{
    public MeetingSuggestionViewModel? Suggestion { get; set; }
    public string? Error { get; set; }
}
