namespace web.Services.AssistantApi.Dtos.Meetings;

/// <summary>Oversigten over mødelyd: møderne med lyd (ikke i papirkurven) og den samlede størrelse.</summary>
public class MeetingAudioOverviewDto
{
    public List<MeetingListItemDto> Items { get; set; } = [];
    public long TotalBytes { get; set; }
}
