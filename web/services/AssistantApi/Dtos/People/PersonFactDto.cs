namespace web.Services.AssistantApi.Dtos.People;

/// <summary>En oplysning om en person.</summary>
public class PersonFactDto
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>User eller Assistant (PersonGenders.FromUser og PersonGenders.FromAssistant).</summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>Fact eller Technical (PersonFactKinds, step 78).</summary>
    public string Kind { get; set; } = PersonFactKinds.Fact;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
