namespace api.Data.Models;

/// <summary>En besked i en samtale. Ejes af samtalen (repositories/Conversations/).</summary>
public class ConversationMessage : EntityBase
{
    public Guid ConversationId { get; set; }
    public Conversation? Conversation { get; set; }

    /// <summary>Samme bruger som samtalen, så alle forespørgsler kan filtrere på UserId (api/.claude/CLAUDE.md).</summary>
    public Guid UserId { get; set; }

    /// <summary>user eller assistant (ConversationRoles).</summary>
    public string Role { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;
    public ConversationMessageStatus Status { get; set; } = ConversationMessageStatus.Complete;

    /// <summary>Modellen, der skrev svaret (kun assistentens beskeder).</summary>
    public string? ModelName { get; set; }

    public int? PromptTokens { get; set; }
    public int? CompletionTokens { get; set; }
    public int? DurationMs { get; set; }

    /// <summary>Værktøjskaldene i svaret som JSON (navn, input, resultat), så de kan vises igen. Kun assistentens beskeder.</summary>
    public string? ToolCallsJson { get; set; }

    /// <summary>Afsnittene fra dokumenterne, svaret fik med (RAG), som JSON med nummer, fil, sti og uddrag. Kun assistentens beskeder.</summary>
    public string? SourcesJson { get; set; }

    /// <summary>Filerne, brugeren vedhæftede beskeden, som JSON med fil, navn og sti. Kun brugerens beskeder.</summary>
    public string? AttachmentsJson { get; set; }

    /// <summary>Hvor brugerens besked kom fra: "voice" (tale ind) eller null (skrevet). Lyden gemmes aldrig (ConversationMessageSources).</summary>
    public string? Source { get; set; }
}
