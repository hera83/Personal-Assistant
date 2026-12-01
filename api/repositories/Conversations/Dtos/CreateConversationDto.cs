namespace api.Repositories.Conversations.Dtos;

/// <summary>En ny samtale. Navnet og Soul'en er brugerens indstillinger, da samtalen blev startet (step 10).</summary>
public class CreateConversationDto
{
    public string Title { get; set; } = string.Empty;
    public string? AssistantName { get; set; }
    public string? Soul { get; set; }

    /// <summary>Gem samtalehistorik var slået fra: samtalen er midlertidig (Conversation.IsTemporary).</summary>
    public bool IsTemporary { get; set; }

    /// <summary>Projektet, samtalen startes i (step 18). Kalderen har tjekket, at det er brugerens.</summary>
    public Guid? ProjectId { get; set; }
}
