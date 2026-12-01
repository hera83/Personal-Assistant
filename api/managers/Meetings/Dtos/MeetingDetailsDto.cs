using api.Repositories.Meetings.Dtos;
using api.Repositories.TranscriptSegments.Dtos;

namespace api.Managers.Meetings.Dtos;

/// <summary>Et møde med transskription, lyd og mappe.</summary>
public class MeetingDetailsDto
{
    public MeetingDto Meeting { get; set; } = new();
    public List<TranscriptSegmentDto> Segments { get; set; } = [];
    public MeetingAudioDto? Audio { get; set; }

    /// <summary>Mappens sti, fx "Møder/2026-11-26 Projektmøde", eller null, når mappen er slettet.</summary>
    public string? FolderPath { get; set; }

    /// <summary>Optagelsen kører på serveren lige nu (også når forbindelsen er faldet).</summary>
    public bool Live { get; set; }

    /// <summary>Længden af det optagede, også mens der optages.</summary>
    public long DurationMs { get; set; }
}
