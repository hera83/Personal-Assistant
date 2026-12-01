namespace api.Dtos.Meetings;

/// <summary>Oversigten over mødelyd: møderne med lyd og den samlede størrelse.</summary>
public class GetAudioOverviewMeetingsResponseDto
{
    public List<MeetingItemDto> Items { get; set; } = [];
    public long TotalBytes { get; set; }
}
