namespace api.Data.Models;

/// <summary>
/// En leverance (step 16): en projektplan eller en POC-specifikation, som rollen Dokumentproduktion skriver ud fra et møde eller en samtale
/// og gemmer som Markdown i dokumenterne (FileId). Laves i baggrunden (MeetingReportWorker).
/// </summary>
public class Deliverable : EntityBase
{
    public Guid UserId { get; set; }
    public DeliverableKind Kind { get; set; }
    public DeliverableStatus Status { get; set; } = DeliverableStatus.Queued;
    public Guid? MeetingId { get; set; }
    public Guid? ConversationId { get; set; }

    /// <summary>Mappen, filen gemmes i.</summary>
    public Guid? FolderId { get; set; }

    /// <summary>Filens navn, fx "POC-specifikation – Projektmøde.md". Får et nummer, hvis navnet er taget.</summary>
    public string FileName { get; set; } = string.Empty;

    public Guid? FileId { get; set; }

    /// <summary>Brugerens ønsker til leverancen, fx "med fokus på sikkerhed".</summary>
    public string? Instructions { get; set; }

    public string? Model { get; set; }
    public string? Error { get; set; }
    public DateTime? CompletedAt { get; set; }

    public Meeting? Meeting { get; set; }
    public Conversation? Conversation { get; set; }
    public DocumentFolder? Folder { get; set; }
    public DocumentFile? File { get; set; }
}
