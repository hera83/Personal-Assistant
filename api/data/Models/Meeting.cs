namespace api.Data.Models;

/// <summary>
/// Et møde, assistenten lytter med i (step 15). Lyden og transskriptionen ligger i mødets mappe under Møder i dokumenterne
/// (FolderId, AudioFileId og TranscriptFileId). Mens der optages, skrives lyden til RecordingPath og får sin række, når optagelsen stopper.
/// </summary>
public class Meeting : EntityBase
{
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public MeetingStatus Status { get; set; } = MeetingStatus.Ready;

    /// <summary>Hvornår brugeren bekræftede, at deltagerne er informeret om optagelsen. Uden det kan optagelsen ikke starte.</summary>
    public DateTime ConsentConfirmedAt { get; set; }

    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }

    /// <summary>Længden af det optagede uden pauser.</summary>
    public long DurationMs { get; set; }

    /// <summary>Mødets mappe, fx Møder/2026-11-26 Projektmøde. null, når mappen er slettet for altid.</summary>
    public Guid? FolderId { get; set; }

    public Guid? AudioFileId { get; set; }
    public Guid? TranscriptFileId { get; set; }

    /// <summary>Lydfilen, mens der optages (relativt til app_files/), indtil den får sin række. null bagefter.</summary>
    public string? RecordingPath { get; set; }

    /// <summary>Transskribér igen (step 16): mødets lyd skrives ned igen med rollen Transskription, før referatet laves.</summary>
    public RetranscriptionStatus RetranscriptionStatus { get; set; } = RetranscriptionStatus.None;

    public DateTime? RetranscribedAt { get; set; }

    /// <summary>Hvorfor Transskribér igen fejlede, uden interne detaljer.</summary>
    public string? RetranscriptionError { get; set; }

    /// <summary>Hvornår hukommelsens baggrundsjob lavede forslag ud fra mødet (step 16). null = ikke endnu.</summary>
    public DateTime? MemoryProcessedAt { get; set; }

    /// <summary>Projektet, mødet hører til (step 18), eller null.</summary>
    public Guid? ProjectId { get; set; }

    public DocumentFolder? Folder { get; set; }
    public DocumentFile? AudioFile { get; set; }
    public DocumentFile? TranscriptFile { get; set; }
    public List<MeetingParticipant> Participants { get; set; } = [];
    public List<MeetingNote> Notes { get; set; } = [];
    public List<MeetingMarker> Markers { get; set; } = [];

    /// <summary>Mødets referat (step 16), når det er oprettet.</summary>
    public MeetingReport? Report { get; set; }
}
