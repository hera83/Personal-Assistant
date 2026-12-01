namespace web.ViewModels.Meetings;

/// <summary>Et møde efter optagelsen: afspilleren, transskriptionen med tidspunkter, markeringer, noter og mappen.</summary>
public class DetailsMeetingsViewModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string StatusKind { get; set; } = string.Empty;
    public string StatusLabel { get; set; } = string.Empty;
    public string WhenText { get; set; } = string.Empty;
    public string DurationText { get; set; } = string.Empty;
    public List<MeetingParticipantViewModel> Participants { get; set; } = [];

    /// <summary>Lyden kan afspilles (den findes og ligger ikke i papirkurven).</summary>
    public bool HasAudio { get; set; }

    public bool AudioInTrash { get; set; }
    public string? AudioSizeText { get; set; }
    public Guid? FolderId { get; set; }
    public string? FolderPath { get; set; }

    /// <summary>Projektet, mødet hører til (step 18), eller null.</summary>
    public Guid? ProjectId { get; set; }

    public string? ProjectName { get; set; }

    /// <summary>Projektets mappe, som leverancer gemmes i som standard.</summary>
    public string? ProjectFolderPath { get; set; }
    public Guid? TranscriptFileId { get; set; }

    /// <summary>Optagelsen er ikke færdig (den kører, holder pause eller er ikke startet).</summary>
    public bool NotStopped { get; set; }

    public List<TranscriptSegmentViewModel> Segments { get; set; } = [];
    public List<MeetingMarkerViewModel> Markers { get; set; } = [];
    public List<MeetingNoteViewModel> Notes { get; set; } = [];
    /// <summary>Referatet (step 16), eller null, mens mødet optager.</summary>
    public MeetingReportViewModel? Report { get; set; }

    public List<web.ViewModels.Deliverables.DeliverableItemViewModel> Deliverables { get; set; } = [];

    /// <summary>Formularen Lav leverance, når mødet er stoppet.</summary>
    public web.ViewModels.Deliverables.CreateDeliverablesViewModel? NewDeliverable { get; set; }

    /// <summary>Referatet, Transskribér igen eller en leverance er i gang, så siden henter tilstanden igen (js/meeting-details.js).</summary>
    public bool Working { get; set; }

    public string? Message { get; set; }
    public string? Error { get; set; }
}
