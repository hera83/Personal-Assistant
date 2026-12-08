namespace api.Tools.PeopleReading.Dtos;

/// <summary>En af assistentens tekniske noter om en person (step 78).</summary>
public class TechnicalNoteItemDto
{
    /// <summary>Notens id til save_technical_note (replaces) og delete_technical_note (note).</summary>
    public Guid NoteId { get; set; }
    public string Text { get; set; } = string.Empty;
}
