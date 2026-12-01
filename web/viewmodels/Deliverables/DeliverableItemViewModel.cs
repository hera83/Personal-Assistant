namespace web.ViewModels.Deliverables;

/// <summary>En leverance på mødets side og siden Leverancer.</summary>
public class DeliverableItemViewModel
{
    public Guid Id { get; set; }

    /// <summary>"Projektplan" eller "POC-specifikation".</summary>
    public string KindName { get; set; } = string.Empty;

    /// <summary>queued, generating, ready eller failed (data-status).</summary>
    public string StatusKind { get; set; } = string.Empty;

    public string StatusLabel { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;

    /// <summary>Filen i dokumenterne, når den er færdig og ikke ligger i papirkurven.</summary>
    public Guid? FileId { get; set; }

    public string? SizeText { get; set; }
    public string? Error { get; set; }
    public string CreatedText { get; set; } = string.Empty;

    /// <summary>"Fra mødet Projektmøde" eller "Fra samtalen …".</summary>
    public string? SourceText { get; set; }

    public Guid? MeetingId { get; set; }
    public string? Instructions { get; set; }
    public bool CanRetry { get; set; }

    /// <summary>Mødet, siden går tilbage til efter Prøv igen (på mødets side), eller null for siden Leverancer.</summary>
    public Guid? ReturnMeetingId { get; set; }
    public bool Working { get; set; }
}
