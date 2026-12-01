using api.Repositories.TranscriptSegments.Dtos;

namespace api.Managers.Meetings.Dtos;

/// <summary>Et mødes transskription til Hent transskription.</summary>
public class MeetingTranscriptDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime? StartedAt { get; set; }
    public long DurationMs { get; set; }

    /// <summary>Optagelsen kører stadig, så transskriptionen bliver længere.</summary>
    public bool Live { get; set; }

    /// <summary>Assistentens navn, som står foran dens svar i transskriptionen.</summary>
    public string AssistantName { get; set; } = string.Empty;

    public List<string> Participants { get; set; } = [];
    public List<TranscriptSegmentDto> Segments { get; set; } = [];
}
