namespace api.Managers.Meetings.Dtos;

/// <summary>Oversigten over mødelyd: møderne med lyd, størrelsen og den samlede størrelse.</summary>
public class MeetingAudioOverviewDto
{
    public List<MeetingSummaryDto> Items { get; set; } = [];
    public long TotalBytes { get; set; }
}
