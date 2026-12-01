namespace api.Dtos.Memory;

/// <summary>En hukommelse eller et forslag. Hedder ikke MemoryItemDto, så den ikke kolliderer med repositoriets.</summary>
public class MemoryEntryDto
{
    public Guid Id { get; set; }

    /// <summary>People, Projects, Preferences eller Other.</summary>
    public string Category { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    /// <summary>Approved (bruges) eller Suggested (venter på brugeren).</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>User (tilføjet på siden), Conversation (Husk eller et forslag fra en samtale) eller Meeting.</summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>Samtalen, den kom fra, eller null (også når samtalen er slettet).</summary>
    public Guid? SourceConversationId { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
