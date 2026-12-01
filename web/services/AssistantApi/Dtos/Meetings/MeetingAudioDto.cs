namespace web.Services.AssistantApi.Dtos.Meetings;

/// <summary>Mødets lydfil i dokumenterne.</summary>
public class MeetingAudioDto
{
    public Guid FileId { get; set; }
    public string Name { get; set; } = string.Empty;
    public long SizeBytes { get; set; }

    /// <summary>Lyden ligger i papirkurven under Dokumenter.</summary>
    public bool InTrash { get; set; }
}
