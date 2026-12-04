namespace api.Managers.Documents.Dtos;

/// <summary>Et Markdown-dokument, der kan eksporteres (step 55, værktøjet Eksportér dokument): filens id, navnet på eksporten og dokumentets sti.</summary>
public class DocumentExportTargetDto
{
    public Guid FileId { get; set; }

    /// <summary>Navnet på den fil, brugeren får, fx "Projektplan.pdf".</summary>
    public string FileName { get; set; } = string.Empty;

    public DocumentExportFormat Format { get; set; }
}
