namespace api.Data.Models;

/// <summary>
/// En opgave (step 16). Opgaverne fra et referat har referatet i MeetingReportId og laves om, når referatet laves igen. Opgaver, brugeren
/// selv har tilføjet, har kun mødet og bliver. Tabellen er selvstændig, så opgaver i step 18 også kan høre til projekter. Modellen hedder
/// TaskItem, fordi Task støder sammen med System.Threading.Tasks.Task.
/// </summary>
public class TaskItem : EntityBase
{
    public Guid UserId { get; set; }
    public Guid? MeetingId { get; set; }
    public Guid? MeetingReportId { get; set; }

    /// <summary>Projektet, opgaven er oprettet i (step 18). Opgaver fra et mødes referat hører til projektet gennem mødet.</summary>
    public Guid? ProjectId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public DateOnly? DueDate { get; set; }
    public bool IsDone { get; set; }
    public DateTime? DoneAt { get; set; }
    public MeetingItemOrigin Origin { get; set; } = MeetingItemOrigin.Decided;
    public List<long> SourceMs { get; set; } = [];
    public int Ordinal { get; set; }

    /// <summary>Et forslag under mødet (step 17): foreslået, bekræftet eller afvist. null for opgaver fra referatet og fra brugeren.</summary>
    public LiveSuggestionStatus? LiveStatus { get; set; }
}
