namespace api.Data.Models;

/// <summary>En note, brugeren skriver under eller efter mødet, evt. med tidspunktet i optagelsen.</summary>
public class MeetingNote : EntityBase
{
    public Guid MeetingId { get; set; }
    public string Text { get; set; } = string.Empty;
    public long? AtMs { get; set; }
}
