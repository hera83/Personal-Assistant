using api.Data.Models;

namespace api.Repositories.TaskItems.Dtos;

public class TaskItemDto
{
    public Guid Id { get; set; }
    public Guid? MeetingId { get; set; }

    /// <summary>Referatet, opgaven kom fra. null = brugeren tilføjede den selv.</summary>
    public Guid? MeetingReportId { get; set; }

    /// <summary>Projektet, opgaven er oprettet i (step 18). Opgaver fra et møde hører til projektet gennem mødet.</summary>
    public Guid? ProjectId { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public DateOnly? DueDate { get; set; }
    public bool IsDone { get; set; }
    public DateTime? DoneAt { get; set; }
    public MeetingItemOrigin Origin { get; set; }
    public List<long> SourceMs { get; set; } = [];
    public int Ordinal { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>Et forslag under mødet (step 17), eller null.</summary>
    public LiveSuggestionStatus? LiveStatus { get; set; }
}
