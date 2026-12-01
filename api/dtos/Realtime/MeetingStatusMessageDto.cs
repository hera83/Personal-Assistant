namespace api.Dtos.Realtime;

/// <summary>Optagelsens tilstand (step 15): svar på meeting_start, meeting_pause, meeting_resume og meeting_stop.</summary>
public class MeetingStatusMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.MeetingStatus;
    public Guid MeetingId { get; set; }

    /// <summary>recording, paused, stopped, not_found eller taken_over (en anden fane eller enhed optager nu).</summary>
    public string State { get; set; } = string.Empty;

    /// <summary>Længden af det optagede uden pauser.</summary>
    public long DurationMs { get; set; }

    /// <summary>Lydfilen i mødets mappe, når optagelsen er stoppet.</summary>
    public Guid? AudioFileId { get; set; }

    /// <summary>Transskription.md i mødets mappe, når optagelsen er stoppet.</summary>
    public Guid? TranscriptFileId { get; set; }
}
