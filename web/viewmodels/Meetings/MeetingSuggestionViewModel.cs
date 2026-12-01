namespace web.ViewModels.Meetings;

/// <summary>
/// Et forslag til en beslutning eller opgave under mødet (step 17) i panelet Beslutninger og opgaver. Bruges også som JSON til
/// js/meeting.js, som laver nye forslag fra meeting_suggestions på realtidskanalen ud fra samme felter.
/// </summary>
public class MeetingSuggestionViewModel
{
    public Guid Id { get; set; }

    /// <summary>decision eller task.</summary>
    public string Kind { get; set; } = MeetingsViewModelMapper.SuggestionDecision;

    public string KindLabel { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;

    /// <summary>Den ansvarlige for en opgave, eller null.</summary>
    public string? Assignee { get; set; }

    /// <summary>Fristen for en opgave som yyyy-MM-dd til datofeltet, eller null.</summary>
    public string? DueDate { get; set; }

    /// <summary>Fristen på dansk, fx "29. nov. 2026".</summary>
    public string? DueDateText { get; set; }

    /// <summary>Hvor i optagelsen det blev sagt (ms), eller null, når modellen ikke sagde det.</summary>
    public long? AtMs { get; set; }

    /// <summary>Tidspunktet i optagelsen, fx "00:12:05", eller "–".</summary>
    public string Timestamp { get; set; } = "–";

    /// <summary>suggested, confirmed eller rejected.</summary>
    public string Status { get; set; } = MeetingsViewModelMapper.SuggestionSuggested;

    public string StatusLabel { get; set; } = string.Empty;
}
