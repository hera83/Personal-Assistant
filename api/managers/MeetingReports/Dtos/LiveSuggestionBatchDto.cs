namespace api.Managers.MeetingReports.Dtos;

/// <summary>Et udtræk under et møde (step 17): mødet, brugeren, som skal have forslagene på realtidskanalen, og de nye forslag (måske ingen).</summary>
public class LiveSuggestionBatchDto
{
    public Guid UserId { get; set; }
    public Guid MeetingId { get; set; }
    public List<LiveSuggestionDto> Suggestions { get; set; } = [];
}
