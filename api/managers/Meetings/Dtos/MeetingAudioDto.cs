namespace api.Managers.Meetings.Dtos;

/// <summary>Mødets lydfil i dokumenterne.</summary>
public class MeetingAudioDto
{
    public Guid FileId { get; set; }
    public string Name { get; set; } = string.Empty;
    public long SizeBytes { get; set; }

    /// <summary>Lyden ligger i papirkurven og kan ikke afspilles, før den er gendannet.</summary>
    public bool InTrash { get; set; }
}
