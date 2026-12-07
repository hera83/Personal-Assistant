namespace api.Dtos.People;

/// <summary>En oplysning om en person.</summary>
public class PersonFactItemDto
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>User (skrevet af brugeren) eller Assistant (gemt af assistenten efter brugerens ja).</summary>
    public string Source { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
