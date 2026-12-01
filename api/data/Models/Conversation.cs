namespace api.Data.Models;

/// <summary>En samtale mellem en bruger og assistenten. Hver samtale starter med frisk kontekst.</summary>
public class Conversation : EntityBase
{
    public Guid UserId { get; set; }

    /// <summary>Begyndelsen af den første besked. Bruges i historikken (step 13).</summary>
    public string Title { get; set; } = string.Empty;

    public DateTime? LastMessageAt { get; set; }

    /// <summary>Har samtalen fået indhold udefra (et værktøj med ReturnsExternalContent)? Så kræver ændrende værktøjer bekræftelse (tools.md regel 11).</summary>
    public bool HasExternalContent { get; set; }

    /// <summary>Assistentens navn, da samtalen blev startet. Ændringer under Indstillinger gælder fra næste nye samtale (step 10). null i ældre samtaler.</summary>
    public string? AssistantName { get; set; }

    /// <summary>Brugerens Soul, da samtalen blev startet. null i ældre samtaler, som så bruger den nuværende.</summary>
    public string? Soul { get; set; }

    /// <summary>
    /// Midlertidig samtale: Gem samtalehistorik var slået fra, da den blev startet (step 13). Den vises ikke under Samtaler, kan ikke
    /// findes, får intet resumé og slettes, når der er gået Conversations:TemporaryRetentionHours siden seneste besked.
    /// </summary>
    public bool IsTemporary { get; set; }

    /// <summary>Et kort resumé, lavet i baggrunden med rollen Hukommelse, når samtalen har stået stille (step 13). null indtil da.</summary>
    public string? Summary { get; set; }

    /// <summary>Seneste besked, da samtalen sidst blev behandlet (resumé og forslag til hukommelse). Er LastMessageAt nyere, behandles den igen.</summary>
    public DateTime? ProcessedAt { get; set; }

    /// <summary>Projektet, samtalen hører til (step 18), eller null.</summary>
    public ConversationProject? ProjectLink { get; set; }

    public List<ConversationMessage> Messages { get; set; } = [];
}
