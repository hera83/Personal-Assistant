namespace api.Repositories.MeetingReports.Dtos;

/// <summary>Et referat, modellen har lavet. Erstatter resuméet og alle punkterne og sætter referatet til Ready som et nyt udkast.</summary>
public class GeneratedMeetingReportDto
{
    public string Summary { get; set; } = string.Empty;
    public string AssistantName { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }
    public List<SaveMeetingReportItemDto> Items { get; set; } = [];
}
