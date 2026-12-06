namespace api.Tools.ProjectNoteAdding.Dtos;

/// <summary>Resultatet af Tilføj note (step 69): projektet, notens id og tekst og en besked til modellen.</summary>
public class ProjectNoteAddedDto
{
    public string Project { get; set; } = string.Empty;
    public Guid NoteId { get; set; }
    public string Text { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
