namespace api.Tools.MeetingSearching.Dtos;

/// <summary>Resultatet af Find møde til modellen.</summary>
public class MeetingSearchResultsDto
{
    public List<MeetingResultDto> Meetings { get; set; } = [];
    public string? Note { get; set; }
}
