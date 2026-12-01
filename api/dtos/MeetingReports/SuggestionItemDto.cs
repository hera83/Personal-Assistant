namespace api.Dtos.MeetingReports;

/// <summary>
/// Et forslag under mødet (step 17). Kind er Decision eller Task, Status Suggested, Confirmed eller Rejected, og Decided er modellens bud
/// på, om det blev besluttet (et bekræftet forslag er altid besluttet). Assignee og DueDate kun for opgaver.
/// </summary>
public class SuggestionItemDto
{
    public Guid Id { get; set; }
    public Guid MeetingId { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public DateOnly? DueDate { get; set; }
    public bool Decided { get; set; }

    /// <summary>Hvor i optagelsen det blev sagt (ms).</summary>
    public List<long> SourceMs { get; set; } = [];

    public string Status { get; set; } = string.Empty;
}
