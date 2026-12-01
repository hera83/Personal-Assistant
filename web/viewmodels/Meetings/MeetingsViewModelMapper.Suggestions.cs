using System.Globalization;
using web.Services.AssistantApi.Dtos.MeetingReports;
using web.Services.AssistantApi.Dtos.Meetings;
using web.ViewModels.Settings;

namespace web.ViewModels.Meetings;

/// <summary>Forslagene under mødet i panelet Beslutninger og opgaver (step 17).</summary>
public static partial class MeetingsViewModelMapper
{
    public const string SuggestionDecision = "decision";
    public const string SuggestionTask = "task";
    public const string SuggestionSuggested = "suggested";
    public const string SuggestionConfirmed = "confirmed";
    public const string SuggestionRejected = "rejected";

    public static LiveMeetingsViewModel ToLiveMeetingsViewModel(this MeetingDto meeting, string assistantName, List<MeetingSuggestionDto> suggestions,
        int? liveSuggestionMinutes)
    {
        var minutes = SettingsViewModelMapper.LiveSuggestionMinutesOf(liveSuggestionMinutes);
        var items = suggestions.Select(ToMeetingSuggestionViewModel).ToList();
        return new LiveMeetingsViewModel
        {
            Id = meeting.Id,
            Title = meeting.Title,
            Status = Status(meeting.Status).Kind,
            DurationMs = meeting.DurationMs,
            DurationText = Timestamp(meeting.DurationMs),
            AssistantName = assistantName,
            Participants = meeting.Participants.Select(ToParticipant).ToList(),
            Segments = meeting.Segments.Select(x => ToSegment(x, assistantName)).ToList(),
            Timeline = Timeline(meeting, items),
            SuggestionsOff = minutes == 0,
            SuggestionInterval = SuggestionInterval(minutes),
            RejectedCount = items.Count(x => x.Status == SuggestionRejected)
        };
    }

    public static MeetingSuggestionViewModel ToMeetingSuggestionViewModel(this MeetingSuggestionDto suggestion)
    {
        var task = string.Equals(suggestion.Kind, "Task", StringComparison.OrdinalIgnoreCase);
        var status = suggestion.Status.ToLowerInvariant() switch
        {
            SuggestionConfirmed => SuggestionConfirmed,
            SuggestionRejected => SuggestionRejected,
            _ => SuggestionSuggested
        };
        long? atMs = suggestion.SourceMs.Count > 0 ? suggestion.SourceMs[0] : null;
        return new MeetingSuggestionViewModel
        {
            Id = suggestion.Id,
            Kind = task ? SuggestionTask : SuggestionDecision,
            KindLabel = task ? "Opgave" : "Beslutning",
            Text = suggestion.Text,
            Assignee = task ? suggestion.Assignee : null,
            DueDate = task ? suggestion.DueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null,
            DueDateText = task ? suggestion.DueDate?.ToString("d. MMM yyyy", Danish) : null,
            AtMs = atMs,
            Timestamp = atMs is { } ms ? Timestamp(ms) : "–",
            Status = status,
            StatusLabel = status switch
            {
                SuggestionConfirmed => "Bekræftet",
                SuggestionRejected => "Afvist",
                _ => "Forslag"
            }
        };
    }

    /// <summary>Bekræft uden Text bekræfter forslaget, som det er. Ret sender teksten (og for en opgave den ansvarlige og fristen).</summary>
    public static ConfirmSuggestionRequestDto ToConfirmSuggestionRequestDto(this ConfirmSuggestionMeetingsViewModel model) => new()
    {
        Text = model.Text?.Trim(),
        Assignee = string.IsNullOrWhiteSpace(model.Assignee) ? null : model.Assignee.Trim(),
        DueDate = model.DueDate
    };

    public static SuggestionResultMeetingsViewModel ToSuggestionResultMeetingsViewModel(MeetingSuggestionViewModel? suggestion, string? error) => new()
    {
        Suggestion = suggestion,
        Error = error
    };

    /// <summary>"hvert andet minut" til teksten over forslagene.</summary>
    public static string SuggestionInterval(int minutes) => minutes switch
    {
        1 => "hvert minut",
        2 => "hvert andet minut",
        5 => "hvert femte minut",
        10 => "hvert tiende minut",
        _ => $"hvert {minutes}. minut"
    };

    // Markeringer, noter og forslag efter tidspunktet. Uden tidspunkt står de sidst, og på samme tidspunkt står brugerens egne først.
    private static List<MeetingTimelineEntryViewModel> Timeline(MeetingDto meeting, List<MeetingSuggestionViewModel> suggestions) =>
        meeting.Markers.Select(x => (AtMs: (long?)x.AtMs, Order: 0, Entry: new MeetingTimelineEntryViewModel { Marker = x.ToMeetingMarkerViewModel() }))
            .Concat(meeting.Notes.Select(x => (x.AtMs, Order: 1, Entry: new MeetingTimelineEntryViewModel { Note = x.ToMeetingNoteViewModel() })))
            .Concat(suggestions.Select(x => (x.AtMs, Order: 2, Entry: new MeetingTimelineEntryViewModel { Suggestion = x })))
            .OrderBy(x => x.AtMs ?? long.MaxValue)
            .ThenBy(x => x.Order)
            .Select(x => x.Entry)
            .ToList();
}
