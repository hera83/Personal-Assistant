namespace api.Data.Models;

/// <summary>
/// Mødereferatet (step 16), ét pr. møde: resumé, og hovedpunkter, beslutninger og åbne spørgsmål i Items, lavet med rollen Dokumentproduktion,
/// når mødet er stoppet. Opgaverne ligger i TaskItems. Referatet er et udkast, indtil brugeren har gennemset det (ReviewedAt). Referat.md i
/// mødets mappe (ReportFileId) skrives ud fra referatet, hver gang det ændres.
/// </summary>
public class MeetingReport : EntityBase
{
    public Guid UserId { get; set; }
    public Guid MeetingId { get; set; }
    public MeetingReportStatus Status { get; set; } = MeetingReportStatus.Pending;
    public string Summary { get; set; } = string.Empty;

    /// <summary>Assistentens navn, da referatet blev lavet, til "Foreslået af …".</summary>
    public string AssistantName { get; set; } = string.Empty;

    /// <summary>Modellen, der lavede referatet.</summary>
    public string? Model { get; set; }

    public DateTime? GeneratedAt { get; set; }

    /// <summary>Hvornår brugeren gennemså referatet. null = udkast.</summary>
    public DateTime? ReviewedAt { get; set; }

    /// <summary>Hvorfor referatet ikke kunne laves (Failed), uden interne detaljer.</summary>
    public string? Error { get; set; }

    public Guid? ReportFileId { get; set; }

    /// <summary>
    /// Referatets UpdatedAt, da Referat.md sidst blev skrevet. Er referatet ændret siden, skriver baggrundsjobbet filen igen, når referatet
    /// har stået stille lidt, så flere rettelser i træk giver én ny version af filen.
    /// </summary>
    public DateTime? ReportFileWrittenAt { get; set; }
    public DocumentFile? ReportFile { get; set; }

    /// <summary>Hvor langt i optagelsen forslagene under mødet er fundet (slutningen af det sidste afsnit, step 17).</summary>
    public long LiveExtractedMs { get; set; }

    /// <summary>Hvornår forslagene under mødet sidst blev fundet. null, før det første udtræk.</summary>
    public DateTime? LiveExtractedAt { get; set; }
    public List<MeetingReportItem> Items { get; set; } = [];
}
