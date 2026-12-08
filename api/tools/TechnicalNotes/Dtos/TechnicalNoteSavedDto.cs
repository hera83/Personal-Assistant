namespace api.Tools.TechnicalNotes.Dtos;

/// <summary>Resultatet af save_technical_note og delete_technical_note (step 78).</summary>
public class TechnicalNoteSavedDto
{
    public Guid PersonId { get; set; }
    public string Person { get; set; } = string.Empty;

    /// <summary>Notens id, som replaces og delete_technical_note bruger.</summary>
    public Guid NoteId { get; set; }

    public string Text { get; set; } = string.Empty;

    /// <summary>"saved", "replaced", "already_known" eller "deleted".</summary>
    public string Status { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;
}
