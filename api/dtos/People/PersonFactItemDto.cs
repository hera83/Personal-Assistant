namespace api.Dtos.People;

/// <summary>En oplysning om en person eller en teknisk note.</summary>
public class PersonFactItemDto
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// User (skrevet af brugeren) eller Assistant (en oplysning gemt af assistenten efter brugerens ja, eller en teknisk note, assistenten selv har
    /// skrevet).
    /// </summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>Fact (en oplysning) eller Technical (en teknisk note til assistenten, step 78).</summary>
    public string Kind { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
