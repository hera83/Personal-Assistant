using api.Data.Models;

namespace api.Managers.MeetingReports.Dtos;

/// <summary>Et forslag under mødet (step 17): en beslutning eller opgave fundet i transskriptionen, som brugeren kan bekræfte, rette eller afvise.</summary>
public class LiveSuggestionDto
{
    public Guid Id { get; set; }
    public Guid MeetingId { get; set; }
    public LiveSuggestionKind Kind { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>Kun opgaver.</summary>
    public string? Assignee { get; set; }

    /// <summary>Kun opgaver.</summary>
    public DateOnly? DueDate { get; set; }

    /// <summary>Modellen mener, at det blev besluttet (og ikke kun nævnt). Et bekræftet forslag er altid besluttet.</summary>
    public bool Decided { get; set; }

    /// <summary>Hvor i optagelsen det blev sagt (starten af afsnittene).</summary>
    public List<long> SourceMs { get; set; } = [];

    public LiveSuggestionStatus Status { get; set; }
}
