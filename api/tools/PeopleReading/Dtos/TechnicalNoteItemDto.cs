namespace api.Tools.PeopleReading.Dtos;

/// <summary>En af assistentens tekniske noter om en person (step 78).</summary>
public class TechnicalNoteItemDto
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;
}
