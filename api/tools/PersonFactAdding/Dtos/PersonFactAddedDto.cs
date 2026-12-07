namespace api.Tools.PersonFactAdding.Dtos;

/// <summary>Resultatet af Tilføj oplysning om person (step 75).</summary>
public class PersonFactAddedDto
{
    public Guid PersonId { get; set; }
    public string Person { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;

    /// <summary>"added" eller "already_known".</summary>
    public string Status { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;
}
