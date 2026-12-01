namespace api.Dtos.Realtime;

/// <summary>Et forslag i meeting_suggestions: kind er decision eller task, og status suggested, confirmed eller rejected.</summary>
public class MeetingSuggestionItemDto
{
    public Guid Id { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public DateOnly? DueDate { get; set; }
    public bool Decided { get; set; }

    /// <summary>Hvor i optagelsen det blev sagt (ms).</summary>
    public List<long> SourceMs { get; set; } = [];

    public string Status { get; set; } = string.Empty;
}
